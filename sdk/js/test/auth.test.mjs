import assert from "node:assert/strict";
import { createHash } from "node:crypto";
import { afterEach, test } from "node:test";
import { createStorage, openPage } from "./fake-page.mjs";
import { createClient, failure, hang, json } from "./fake-server.mjs";

const PAGE = "https://front.example/cellar?q=a%20b&tab=wines#list";
const CODE = "fake-code-0123456789";
const EXPIRES = "2100-01-01T00:00:00Z";
const SERVER = "https://ploud.example.com";
const token = signedIn();

function signedIn(values = {}) {
  return json({ ploud_token: "signed-in", access: "write", expires: EXPIRES, server: SERVER, ...values });
}

let page;
afterEach(() => page?.close());

function open(href = PAGE, storage) {
  page = openPage(href, storage);
}

function createFront(answers = [token], options = {}) {
  return createClient(answers, { token: undefined, ...options });
}

async function startSignIn(ploud, options) {
  await ploud.auth.signIn(options);
  return new URL(page.assigned).searchParams;
}

function answer(state, values = { code: CODE }) {
  page.location.href = `https://front.example/cellar?q=a%20b&tab=wines#${new URLSearchParams({ ...values, state })}`;
}

test("signing in sends the browser to PLOC, then exchanges the code", async () => {
  open();
  const { ploud, requests } = createFront([token, json({ id: "w1" })]);
  const query = await startSignIn(ploud, { access: "write" });
  assert.equal(new URL(page.assigned).origin + new URL(page.assigned).pathname, new URL("https://api.PLOC.co/v1/sdk/auth").href);
  assert.equal(query.get("redirect_uri"), "https://front.example/cellar?q=a%20b&tab=wines");
  assert.equal(query.get("access"), "write");
  assert.equal(requests.length, 0);

  answer(query.get("state"));
  assert.deepEqual(await ploud.auth.complete(), { access: "write", expires: EXPIRES });
  assert.equal(page.location.href, PAGE);
  const { Code: code, Verifier: verifier, Redirect_Uri: redirectUri } = JSON.parse(requests[0].body);
  assert.equal(requests[0].url.href, new URL("https://api.PLOC.co/v1/sdk/token").href);
  assert.equal(requests[0].headers.Authorization, undefined);
  assert.equal(code, CODE);
  assert.match(verifier, /^[\w-]{43,128}$/);
  assert.equal(redirectUri, query.get("redirect_uri"));
  assert.equal(createHash("sha256").update(verifier).digest("base64url"), query.get("challenge"));

  await ploud.wines.get("w1");
  assert.equal(requests[1].headers.Authorization, "Bearer signed-in");
});

test("every sign-in uses new secrets and asks to read by default", async () => {
  open();
  const { ploud } = createFront();
  const first = await startSignIn(ploud);
  const second = await startSignIn(ploud);
  assert.equal(first.get("access"), "read");
  assert.notEqual(first.get("state"), second.get("state"));
  assert.match(first.get("state"), /^ploud-[\w-]{43}$/);
  assert.notEqual(first.get("challenge"), second.get("challenge"));
});

test("the session is found again after a reload, for the same server only", async () => {
  open();
  const { ploud } = createFront();
  answer((await startSignIn(ploud)).get("state"));
  await ploud.auth.complete();
  const { storage } = page;
  page.close();
  open(PAGE, storage);

  const { ploud: reloaded, requests } = createFront([json({ id: "w1" })]);
  assert.equal((await reloaded.auth.complete()).access, "write");
  await reloaded.wines.get("w1");
  assert.equal(requests[0].headers.Authorization, "Bearer signed-in");
  assert.equal(await createFront([], { baseUrl: "https://other.example.com" }).ploud.auth.complete(), null);
});

test("without a sign-in there is no session", async () => {
  open();
  const { ploud, requests } = createFront();
  assert.equal(await ploud.auth.complete(), null);
  assert.equal(requests.length, 0);
  assert.equal(page.location.href, PAGE);
});

test("an answer that this page did not ask for is refused", async () => {
  open();
  const { ploud, requests } = createFront();
  await startSignIn(ploud);
  answer("ploud-another-state-0123456789");
  await assert.rejects(ploud.auth.complete(), { code: "sign_in_mismatch" });
  assert.equal(requests.length, 0);
  assert.ok(!page.location.href.includes("state="));
});

test("an old answer does not replace the current session", async () => {
  open();
  const { ploud, requests } = createFront();
  const state = (await startSignIn(ploud)).get("state");
  answer(state);
  await ploud.auth.complete();
  answer(state);
  assert.equal((await ploud.auth.complete()).access, "write");
  assert.equal(requests.length, 1);
});

for (const [received, expected] of [["access_denied", "access_denied"], ["<other>", "sign_in_failed"]]) {
  test(`the answer ${received} is reported as ${expected}`, async () => {
    open();
    const { ploud, requests } = createFront();
    answer((await startSignIn(ploud)).get("state"), { error: received });
    await assert.rejects(ploud.auth.complete(), { name: "PloudError", code: expected });
    assert.equal(page.location.href, PAGE);
    assert.equal(requests.length, 0);
  });
}

test("two simultaneous calls exchange the code once", async () => {
  open();
  const { ploud, requests } = createFront();
  answer((await startSignIn(ploud)).get("state"));
  const [first, second] = await Promise.all([ploud.auth.complete(), ploud.auth.complete()]);
  assert.deepEqual(first, second);
  assert.equal(requests.length, 1);
});

for (const [response, code] of [[json({ Status: "Error", Reason: "InvalidCode" }, 400), "code_refused"], [failure(503), "sign_in_unavailable"], [failure(500), "sign_in_failed"], [new TypeError("network"), null]]) {
  test(`the code is never sent twice (${response.status ?? "network"})`, async () => {
    open();
    const { ploud, requests } = createFront([response]);
    answer((await startSignIn(ploud)).get("state"));
    await assert.rejects(ploud.auth.complete(), { code });
    assert.equal(await ploud.auth.complete(), null);
    assert.equal(requests.length, 1);
  });
}

test("a refused, revoked or expired token ends the session", async () => {
  for (const end of [
    ploud => assert.rejects(ploud.wines.get("w1"), { status: 401 }),
    ploud => ploud.token.revoke()
  ]) {
    open();
    const { ploud } = createFront([token, end.toString().includes("revoke") ? json({ status: "success" }) : failure(401)]);
    answer((await startSignIn(ploud)).get("state"));
    await ploud.auth.complete();
    await end(ploud);
    assert.equal(page.storage.items.size, 0);
    page.close();
  }

  open();
  const { ploud } = createFront([signedIn({ ploud_token: "old", expires: "2001-01-01T00:00:00Z" })]);
  answer((await startSignIn(ploud)).get("state"));
  await ploud.auth.complete();
  assert.equal(await ploud.auth.complete(), null);
});

test("renewing the token extends the session", async () => {
  open();
  const { ploud } = createFront([token, json({ expires: "2101-01-01T00:00:00Z" })]);
  answer((await startSignIn(ploud)).get("state"));
  await ploud.auth.complete();
  await ploud.token.renew();
  assert.equal((await ploud.auth.complete()).expires, "2101-01-01T00:00:00Z");
});

test("the front can choose where the session is kept", async () => {
  open();
  const storage = createStorage();
  const { ploud } = createFront([token], { storage });
  answer((await startSignIn(ploud)).get("state"));
  await ploud.auth.complete();
  assert.equal(page.storage.items.size, 0);
  assert.equal(storage.items.size, 1);
});

test("a wrong use of the sign-in is explained", async () => {
  await assert.rejects(createFront().ploud.auth.signIn(), TypeError);
  open();
  await assert.rejects(createClient([]).ploud.auth.signIn(), /without the token option/);
  await assert.rejects(createFront().ploud.auth.signIn({ returnUrl: "https://other.example/" }), /same site/);
  assert.equal(page.assigned, null);
});

test("the hash of the front is left alone", async () => {
  const href = "https://front.example/#code=other&state=other";
  open(href);
  const { ploud, requests } = createFront();
  assert.equal(await ploud.auth.complete(), null);
  assert.equal(page.location.href, href);
  assert.equal(requests.length, 0);
});

test("a token for another server is never sent to this one", async () => {
  for (const server of ["https://other.example.com", "https://ploud.example.com.other.example", "http://ploud.example.com", "ploud", ""]) {
    open();
    const { ploud, requests } = createFront([signedIn({ server })]);
    answer((await startSignIn(ploud)).get("state"));
    await assert.rejects(ploud.auth.complete(), { name: "PloudError", code: "wrong_server", server });
    assert.equal(await ploud.auth.complete(), null);
    await ploud.wines.get("w1");
    assert.equal(requests.length, 2);
    assert.equal(requests[1].headers.Authorization, undefined);
    page.close();
  }
});

test("the address of the server can be written in another way", async () => {
  for (const server of ["https://ploud.example.com/", "https://PLOUD.example.com:443", "https://ploud.example.com/v1/", "ploud.example.com"]) {
    open();
    const { ploud } = createFront([signedIn({ server })]);
    answer((await startSignIn(ploud)).get("state"));
    assert.equal((await ploud.auth.complete()).access, "write");
    page.close();
  }
});

test("an incomplete answer from PLOC does not open a session", async () => {
  for (const values of [{ ploud_token: undefined }, { ploud_token: "a b" }, { access: "admin" }, { expires: "soon" }, { expires: 86400 }, { expires: "86400" }, { server: undefined }]) {
    open();
    const { ploud } = createFront([signedIn(values)]);
    answer((await startSignIn(ploud)).get("state"));
    await assert.rejects(ploud.auth.complete(), { code: "sign_in_failed" });
    assert.equal(await ploud.auth.complete(), null);
    page.close();
  }
});

test("a page without https is refused before leaving it", async () => {
  open("http://localhost:5173/");
  await assert.rejects(createFront().ploud.auth.signIn(), /token option/);
  assert.equal(page.assigned, null);
});

test("signing in again does not send the current token to PLOC", async () => {
  open();
  const { ploud, requests } = createFront();
  answer((await startSignIn(ploud)).get("state"));
  await ploud.auth.complete();
  answer((await startSignIn(ploud)).get("state"));
  await ploud.auth.complete();
  assert.equal(requests.length, 2);
  assert.deepEqual(Object.keys(requests[1].headers), ["Content-Type"]);
});

test("an aborted call does not lose the sign-in", async () => {
  open();
  let finish;
  const { ploud, requests } = createFront([(url, init) => Promise.race([
    hang(url, init),
    new Promise(resolve => { finish = () => resolve(token); })
  ])]);
  answer((await startSignIn(ploud)).get("state"));
  const controller = new AbortController();
  const first = ploud.auth.complete({ signal: controller.signal });
  const second = ploud.auth.complete();
  controller.abort();
  await assert.rejects(first, { name: "AbortError" });
  finish();
  assert.equal((await second).access, "write");
  assert.equal((await ploud.auth.complete()).access, "write");
  assert.equal(requests.length, 1);
});

test("PLOC has a limited time to answer", async () => {
  open();
  const { ploud } = createFront([hang]);
  answer((await startSignIn(ploud)).get("state"));
  await assert.rejects(ploud.auth.complete({ timeout: 20 }), { name: "PloudTimeoutError" });
  assert.equal(await ploud.auth.complete(), null);
});

test("an expired session leaves the storage", async () => {
  open();
  const { ploud } = createFront([signedIn({ expires: "2001-01-01T00:00:00Z" })]);
  answer((await startSignIn(ploud)).get("state"));
  await ploud.auth.complete();
  assert.equal(await ploud.auth.complete(), null);
  assert.equal(page.storage.items.size, 0);
});

test("a plus sign in the code is kept", async () => {
  open();
  const { ploud, requests } = createFront();
  const state = (await startSignIn(ploud)).get("state");
  page.location.href = `https://front.example/#code=a+b/c==&state=${state}`;
  await ploud.auth.complete();
  assert.equal(JSON.parse(requests[0].body).Code, "a+b/c==");
});

test("an old answer is not sent back to PLOC, and the access is checked", async () => {
  open("https://front.example/cellar#code=old&state=ploud-old");
  const { ploud } = createFront();
  assert.equal((await startSignIn(ploud)).get("redirect_uri"), "https://front.example/cellar");
  answer(JSON.parse(page.storage.getItem(`ploud:${SERVER}:signin`)).state);
  await ploud.auth.complete();
  assert.equal(page.location.href, "https://front.example/cellar?q=a%20b&tab=wines");
  await assert.rejects(ploud.auth.signIn({ access: "admin" }), /read or write/);
});
