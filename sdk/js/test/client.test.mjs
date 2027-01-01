import assert from "node:assert/strict";
import { test } from "node:test";
import { createPloudClient, NONE, PloudApiError, PloudError, PloudNetworkError, PloudTimeoutError } from "../src/ploud.js";
import { changes, createClient, failure, hang, json } from "./fake-server.mjs";

const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/;

function page(items, number, totalItems, totalPages) {
  return json({ items, page: number, pageSize: 200, totalItems, totalPages });
}

function skipDelays(t) {
  const { setTimeout: original } = globalThis;
  const delays = [];
  t.mock.method(globalThis, "setTimeout", (callback, delay) => {
    if (delay < 5_000) {
      delays.push(delay);
      return original(callback, 0);
    }

    return original(callback, delay);
  });
  return delays;
}

function countUrls(t) {
  const active = new Set();
  let next = 0;
  t.mock.method(URL, "createObjectURL", () => {
    const url = `blob:${next++}`;
    active.add(url);
    return url;
  });
  t.mock.method(URL, "revokeObjectURL", url => assert.ok(active.delete(url), url));
  return active;
}

test("the address must be safe", () => {
  for (const baseUrl of ["http://ploud.example.com", "ftp://ploud.example.com", "https://user:password@ploud.example.com", "https://ploud.example.com?a=1", "ploud", undefined]) {
    assert.throws(() => createPloudClient({ baseUrl }), TypeError, String(baseUrl));
  }

  for (const baseUrl of ["http://localhost:8080", "http://127.0.0.1", "http://[::1]:5000", "https://ploud.example.com/"]) {
    createPloudClient({ baseUrl });
  }
});

test("the path of the address is kept", async () => {
  const { ploud, requests } = createClient([], { baseUrl: "https://example.com/ploud/" });
  await ploud.cellar.summary();
  assert.equal(requests[0].url.href, "https://example.com/ploud/v2/cellar");
});

test("filters are written in the address", async () => {
  const { ploud, requests } = createClient();
  await ploud.wines.list({ region: NONE, vintage: [2018, 2019], inStock: true, isFavorite: false, q: "château & co", color: undefined });
  assert.deepEqual(Object.fromEntries(requests[0].url.searchParams), {
    region: "none", vintage: "2018,2019", inStock: "true", isFavorite: "false", q: "château & co"
  });
  await assert.rejects(ploud.wines.list({ region: null }), TypeError);
  await assert.rejects(ploud.wines.list({ tag: ["a,b", "c"] }), TypeError);
  assert.equal(requests.length, 1);
});

test("identifiers are encoded and never change the route", async () => {
  const { ploud, requests } = createClient();
  await ploud.wines.get("a/../b?c#d");
  assert.equal(requests[0].url.pathname, "/v2/cellar/wines/a%2F..%2Fb%3Fc%23d");

  for (const id of ["", ".", "..", undefined, null]) {
    await assert.rejects(ploud.wines.get(id), TypeError);
    await assert.rejects(ploud.wines.delete({ id, timestamp: 1 }), TypeError);
  }

  assert.equal(requests.length, 1);
});

test("requests carry only the expected headers and options", async () => {
  const { ploud, requests } = createClient([changes()], { language: "fr" });
  await ploud.wines.get("w1");
  await ploud.wines.create({ name: "Exemple" }, { language: "en" });
  await ploud.documents.upload({ name: "Exemple", file: new Blob(["a"]) });
  await ploud.server.version();
  assert.deepEqual(requests.map(request => request.headers), [
    { Authorization: "Bearer fake-token", "x-ploc-language": "fr" },
    { Authorization: "Bearer fake-token", "Content-Type": "application/json", "x-ploc-language": "en" },
    { Authorization: "Bearer fake-token", "x-ploc-language": "fr" },
    {}
  ]);

  for (const request of requests) {
    assert.equal(request.credentials, "omit");
    assert.equal(request.redirect, "error");
    assert.equal(request.referrerPolicy, "no-referrer");
    assert.equal(request.cache, "no-store");
  }
});

test("a creation gets an identifier and returns the object", async () => {
  const { ploud, requests } = createClient([(_, { body }) => changes([
    { type: "country", data: { id: "2584" } },
    { type: "wine", data: { id: JSON.parse(body).id, name: "Exemple" } }
  ])]);
  const result = await ploud.wines.create({ name: "Exemple" });
  assert.match(JSON.parse(requests[0].body).id, UUID);
  assert.equal(result.object.name, "Exemple");
  assert.equal(result.saved.length, 2);

  await ploud.wines.create({ id: "chosen" });
  assert.equal(JSON.parse(requests[1].body).id, "chosen");
});

test("identifiers are valid without randomUUID", async t => {
  t.mock.method(crypto, "randomUUID");
  Object.defineProperty(crypto, "randomUUID", { value: undefined, configurable: true });
  t.after(() => delete crypto.randomUUID);
  const { ploud, requests } = createClient([changes()]);
  await ploud.wines.create({});
  assert.match(JSON.parse(requests[0].body).id, UUID);
});

test("a change and a deletion send the version of the object", async () => {
  const { ploud, requests } = createClient([changes()]);
  const wine = { id: "w1", timestamp: 7, name: "Exemple" };
  assert.equal((await ploud.wines.update(wine, { note: 92, comments: null })).object, null);
  await ploud.wines.delete(wine);
  assert.deepEqual(JSON.parse(requests[0].body), { note: 92, comments: null, timestamp: 7 });
  assert.equal(requests[1].url.search, "?timestamp=7");
  assert.equal(requests[1].body, undefined);
});

test("a batch gets identifiers and encodes files", async () => {
  const { ploud, requests } = createClient([changes()]);
  const bytes = new Uint8Array(100_000).map((_, index) => index);
  await ploud.cellar.batch([
    { action: "update", type: "wine", id: "w1", timestamp: 1, data: { note: 92 } },
    { action: "create", type: "document", data: { name: "a", content: new Blob([bytes]) } },
    { action: "delete", type: "order", id: "o1", timestamp: 2 }
  ]);
  const { operations } = JSON.parse(requests[0].body);
  assert.deepEqual(operations[0], { action: "update", type: "wine", id: "w1", timestamp: 1, data: { note: 92 } });
  assert.match(operations[1].id, UUID);
  assert.deepEqual(Buffer.from(operations[1].data.content, "base64"), Buffer.from(bytes));
  assert.deepEqual(operations[2], { action: "delete", type: "order", id: "o1", timestamp: 2 });
});

test("files that are too large are not sent", async () => {
  const { ploud, requests } = createClient([changes()]);
  const file = new Blob([new Uint8Array(11 * 1024 * 1024)]);
  const large = new Blob([file, file]);
  const isTooLarge = error => error instanceof PloudError && error.code === "document_too_large";
  await assert.rejects(ploud.documents.upload({ file: large }), isTooLarge);
  await assert.rejects(ploud.documents.create({ content: large }), isTooLarge);
  await assert.rejects(ploud.cellar.batch([
    { action: "create", type: "document", data: { content: file } },
    { action: "create", type: "document", data: { content: file } }
  ]), isTooLarge);
  await assert.rejects(ploud.documents.upload({ name: "a" }), TypeError);
  assert.equal(requests.length, 0);
});

test("an upload sends two parts", async () => {
  const { ploud, requests } = createClient([changes()]);
  await ploud.documents.upload({ name: "Étiquette", parent: { type: "wine", id: "w1" }, file: new File(["abc"], "a.png", { type: "image/png" }) });
  const { body } = requests[0];
  const { id, ...data } = JSON.parse(body.get("data"));
  assert.match(id, UUID);
  assert.deepEqual(data, { name: "Étiquette", parent: { type: "wine", id: "w1" } });
  assert.equal(await body.get("file").text(), "abc");
  assert.deepEqual([...body.keys()], ["data", "file"]);
});

test("all reads every page and starts again when the list changes", async () => {
  const { ploud, requests } = createClient([
    page([{ id: "a" }, { id: "b" }], 1, 3, 2),
    page([{ id: "c" }], 2, 4, 2),
    page([{ id: "a" }, { id: "b" }], 1, 4, 2),
    page([{ id: "b" }, { id: "d" }], 2, 4, 2)
  ]);
  const wines = await ploud.wines.all({ inStock: true });
  assert.deepEqual(wines.map(wine => wine.id), ["a", "b", "d"]);
  assert.deepEqual(requests.map(({ url }) => url.searchParams.get("page")), ["1", "2", "1", "2"]);
  assert.ok(requests.every(({ url }) => url.searchParams.get("pageSize") === "200" && url.searchParams.get("inStock") === "true"));
});

test("all gives up when the list keeps changing", async () => {
  let total = 0;
  const { ploud, requests } = createClient([() => page([], 1, total++, 2)]);
  await assert.rejects(ploud.wines.all(), { code: "list_changed" });
  assert.equal(requests.length, 8);
});

test("all keeps objects without an identifier", async () => {
  const { ploud } = createClient([page([{ code: "unused" }, { code: "unused" }], 1, 2, 1)]);
  assert.equal((await ploud.issues.all()).length, 2);
});

test("pages keeps the page size and stops when the list changes", async () => {
  const { ploud, requests } = createClient([page([1], 1, 2, 2), page([2], 2, 3, 2)]);
  const pages = ploud.orders.pages({ pageSize: 1 });
  assert.deepEqual((await pages.next()).value.items, [1]);
  await assert.rejects(pages.next(), { code: "list_changed" });
  assert.equal(requests[0].url.searchParams.get("pageSize"), "1");
});

test("errors describe the answer without private data", async () => {
  const { ploud } = createClient([failure(400, "invalid_parameter", { parameter: "data.wine", operation: 1, count: 2 })]);
  const error = await ploud.wines.list({ q: "secret search" }).catch(error => error);
  assert.ok(error instanceof PloudApiError);
  assert.equal(error.name, "PloudApiError");
  assert.deepEqual({ ...error }, {
    name: "PloudApiError", code: "invalid_parameter", method: "GET", path: "/v2/cellar/wines", status: 400, parameter: "data.wine", operation: 1, count: 2
  });
  assert.doesNotMatch(JSON.stringify(error) + error.message + error.stack, /secret|fake-token/);
});

test("errors without a PLOUD body have no code", async () => {
  for (const body of ["", "<html>", "null", "[]", "{\"error\":\"proxy\"}"]) {
    const { ploud } = createClient([new Response(body, { status: 404 })]);
    await assert.rejects(ploud.wines.get("w1"), { status: 404, code: null });
  }
});

test("an unreadable success is a network error", async () => {
  const { ploud } = createClient([new Response("<html>")], { retry: 0 });
  await assert.rejects(ploud.wines.get("w1"), PloudNetworkError);
});

test("reads are retried", async t => {
  const delays = skipDelays(t);

  for (const answer of [new TypeError("fetch failed"), failure(503), new Response("<html>", { status: 503 })]) {
    const { ploud, requests } = createClient([answer, answer, json({ id: "w1" })]);
    assert.equal((await ploud.wines.get("w1")).id, "w1");
    assert.equal(requests.length, 3);
  }

  assert.ok(delays[0] >= 375 && delays[0] <= 625, String(delays[0]));
  assert.ok(delays[1] >= 1_125 && delays[1] <= 1_875, String(delays[1]));

  const { ploud, requests } = createClient([failure(503)]);
  await assert.rejects(ploud.wines.get("w1"), { status: 503 });
  assert.equal(requests.length, 3);
});

test("retries can be disabled", async () => {
  const { ploud, requests } = createClient([failure(503)], { retry: 0 });
  await assert.rejects(ploud.wines.get("w1"), { status: 503 });
  assert.equal(requests.length, 1);
});

test("a write is retried only after a refusal of PLOUD, with the same identifier", async t => {
  skipDelays(t);
  const { ploud, requests } = createClient([failure(503, "cellar_unavailable"), changes()]);
  await ploud.wines.create({ name: "Exemple" });
  assert.equal(requests.length, 2);
  assert.equal(requests[0].body, requests[1].body);

  const proxy = createClient([new Response("<html>", { status: 503 })]);
  await assert.rejects(proxy.ploud.wines.create({}), { status: 503 });
  assert.equal(proxy.requests.length, 1);

  const network = createClient([new TypeError("fetch failed")]);
  const error = await network.ploud.wines.create({}).catch(error => error);
  assert.ok(error instanceof PloudNetworkError);
  assert.equal(error.outcome, "unknown");
  assert.equal(error.objectId, JSON.parse(network.requests[0].body).id);
  assert.equal(network.requests.length, 1);
});

test("a duplication and an optimization are never retried", async () => {
  for (const send of [ploud => ploud.racks.duplicate("r1"), ploud => ploud.cellar.optimize()]) {
    const { ploud, requests } = createClient([failure(503, "cellar_unavailable")]);
    await assert.rejects(send(ploud), { status: 503 });
    assert.equal(requests.length, 1);
  }
});

test("other errors are not retried", async () => {
  for (const status of [400, 401, 403, 404, 405, 409, 413, 415, 500]) {
    const { ploud, requests } = createClient([failure(status)]);
    await assert.rejects(ploud.wines.get("w1"), { status });
    assert.equal(requests.length, 1, String(status));
  }
});

test("a timeout is not retried", async () => {
  const { ploud, requests } = createClient([hang]);
  const error = await ploud.wines.get("w1", { timeout: 5 }).catch(error => error);
  assert.ok(error instanceof PloudTimeoutError);
  assert.equal(error.outcome, null);
  assert.equal(requests.length, 1);
  await assert.rejects(ploud.wines.create({}, { timeout: 5 }), { name: "PloudTimeoutError", outcome: "unknown" });
});

test("an aborted request rejects with the reason of the signal", async () => {
  const { ploud, requests } = createClient([hang]);
  const controller = new AbortController();
  const result = ploud.wines.get("w1", { signal: controller.signal });
  setTimeout(() => controller.abort(), 5);
  await assert.rejects(result, { name: "AbortError" });
  await assert.rejects(ploud.wines.get("w1", { signal: controller.signal }), { name: "AbortError" });
  assert.equal(requests.length, 1);
});

test("aborting stops the wait before a retry", async () => {
  const { ploud, requests } = createClient([failure(503)]);
  const controller = new AbortController();
  const result = ploud.wines.get("w1", { signal: controller.signal });
  setTimeout(() => controller.abort(), 20);
  await assert.rejects(result, { name: "AbortError" });
  assert.equal(requests.length, 1);
});

test("the token is read before each request", async () => {
  let number = 0;
  const { ploud, requests } = createClient([], { token: async () => `token-${++number}` });
  await ploud.wines.get("w1");
  await ploud.wines.get("w1");
  assert.deepEqual(requests.map(({ headers }) => headers.Authorization), ["Bearer token-1", "Bearer token-2"]);
});

test("an invalid token is never written in an error", async () => {
  const { ploud, requests } = createClient([], { token: "secret\ntoken" });
  const error = await ploud.wines.get("w1").catch(error => error);
  assert.ok(error instanceof TypeError);
  assert.doesNotMatch(error.message, /secret/);
  assert.equal(requests.length, 0);
});

test("one sign-in serves every refused request", async () => {
  let calls = 0;
  const answer = (_, { headers }) => headers.Authorization === "Bearer new" ? json({ id: "w1" }) : failure(401);
  const { ploud, requests } = createClient([answer], {
    onUnauthorized: async () => {
      calls++;
      await new Promise(resolve => setTimeout(resolve, 5));
      return "new";
    }
  });
  await Promise.all([ploud.wines.get("w1"), ploud.wines.get("w2"), ploud.wines.create({}).catch(() => {})]);
  assert.equal(calls, 1);
  assert.equal(requests.length, 6);
  await ploud.wines.get("w3");
  assert.equal(requests.at(-1).headers.Authorization, "Bearer new");
  assert.equal(requests.length, 7);
});

test("a refused sign-in returns the first error and can be tried again", async () => {
  const tokens = [null, "still-refused", "new"];
  const answer = (_, { headers }) => headers.Authorization === "Bearer new" ? json({ id: "w1" }) : failure(401);
  const { ploud } = createClient([answer], { token: () => "old", onUnauthorized: () => tokens.shift() });
  await assert.rejects(ploud.wines.get("w1"), { status: 401 });
  await assert.rejects(ploud.wines.get("w1"), { status: 401 });
  assert.equal((await ploud.wines.get("w1")).id, "w1");
  assert.equal(tokens.length, 0);
});

test("a revocation never signs in again and closes the client", async t => {
  const refused = createClient([failure(401)], { onUnauthorized: () => assert.fail() });
  await assert.rejects(refused.ploud.token.revoke(), { status: 401 });

  const active = countUrls(t);
  const { ploud, requests } = createClient([json({})]);
  await ploud.documents.objectUrl("d1");
  await ploud.token.revoke();
  assert.equal(active.size, 0);
  await assert.rejects(ploud.wines.get("w1"), { code: "client_closed" });
  await assert.rejects(ploud.documents.objectUrl("d1"), { code: "client_closed" });
  await assert.rejects(ploud.translations.get("fr"), { code: "client_closed" });
  assert.equal(requests.length, 2);
});

test("a request refused after the client is closed does not sign in", async () => {
  let respond;
  const { ploud } = createClient([() => new Promise(resolve => {
    respond = () => resolve(failure(401));
  })], { onUnauthorized: () => assert.fail() });
  const result = ploud.cellar.summary();
  await new Promise(resolve => setTimeout(resolve, 5));
  ploud.close();
  respond();
  await assert.rejects(result, { status: 401 });
});

test("a token that is already revoked closes the client", async () => {
  const { ploud } = createClient([failure(401)]);
  await assert.rejects(ploud.token.revoke(), { status: 401 });
  await assert.rejects(ploud.wines.get("w1"), { code: "client_closed" });
});

test("a timeout can be disabled", async () => {
  const answer = async () => {
    await new Promise(resolve => setTimeout(resolve, 20));
    return json({ id: "w1" });
  };
  const { ploud } = createClient([answer], { timeout: Infinity });
  assert.equal((await ploud.wines.get("w1")).id, "w1");
  assert.equal((await ploud.wines.get("w1", { timeout: 2 ** 31 })).id, "w1");
});

test("an invalid language is refused before the request", async () => {
  const { ploud, requests } = createClient([changes()]);
  await assert.rejects(ploud.wines.create({}, { language: "fr\nX: y" }), TypeError);
  assert.equal(requests.length, 0);
});

test("released documents do not keep more than 100 MB", async t => {
  const active = countUrls(t);
  const { ploud } = createClient([new Response(new Uint8Array(30 * 1024 * 1024))]);

  for (let index = 0; index < 5; index++) {
    (await ploud.documents.objectUrl(`d${index}`)).release();
  }

  assert.equal(active.size, 3);
});

test("translations are read once per language", async () => {
  const { ploud, requests } = createClient([json({ language: "fr", translations: {} })], { language: "fr" });
  await ploud.translations.get();
  await ploud.translations.get("fr");
  await ploud.translations.get("en");
  assert.deepEqual(requests.map(({ url }) => url.search), ["?language=fr", "?language=en"]);
});

test("the content keeps the type chosen by the server", async () => {
  const { ploud } = createClient([new Response("<p>", { headers: { "Content-Type": "application/octet-stream" } })]);
  const { blob, contentType } = await ploud.documents.content("html");
  assert.equal(contentType, "application/octet-stream");
  assert.equal(blob.type, "application/octet-stream");
  assert.equal(await blob.text(), "<p>");
});

test("a document is shared until its last release", async t => {
  const active = countUrls(t);
  const { ploud, requests } = createClient([new Response("a")]);
  const [first, second] = await Promise.all([ploud.documents.objectUrl("d1"), ploud.documents.objectUrl("d1")]);
  assert.equal(first.url, second.url);
  first.release();
  first.release();
  assert.equal(active.size, 1);
  second.release();
  const third = await ploud.documents.objectUrl("d1");
  assert.equal(third.url, first.url);
  assert.equal(requests.length, 1);
  ploud.close();
  third.release();
  assert.equal(active.size, 0);
});

test("only a hundred released documents are kept", async t => {
  const active = countUrls(t);
  const { ploud, requests } = createClient([new Response("a")]);
  const kept = await ploud.documents.objectUrl("kept");

  for (let index = 0; index < 101; index++) {
    (await ploud.documents.objectUrl(`d${index}`)).release();
  }

  assert.equal(active.size, 101);
  assert.ok(active.has(kept.url));
  await ploud.documents.objectUrl("d100");
  assert.equal(requests.length, 102);
  await ploud.documents.objectUrl("d0");
  assert.equal(requests.length, 103);
});

test("a deleted document leaves the cache", async t => {
  const active = countUrls(t);
  const { ploud } = createClient([(_, { method }) => method === "GET" ? new Response("a") : changes([], [{ type: "document", id: "d1" }, { type: "document", id: "d2" }])]);
  const shown = await ploud.documents.objectUrl("d1");
  (await ploud.documents.objectUrl("d2")).release();
  await ploud.documents.delete({ id: "d1", timestamp: 1 });
  assert.deepEqual([...active], [shown.url]);
  shown.release();
  assert.equal(active.size, 0);
});

test("aborting one display keeps the download of the others", async t => {
  const active = countUrls(t);
  let respond;
  let downloadSignal;
  const { ploud, requests } = createClient([(_, { signal }) => {
    downloadSignal = signal;
    return new Promise((resolve, reject) => {
      respond = () => resolve(new Response("a"));
      signal.addEventListener("abort", () => reject(signal.reason));
    });
  }]);
  const controller = new AbortController();
  const aborted = ploud.documents.objectUrl("d1", { signal: controller.signal });
  const kept = ploud.documents.objectUrl("d1");
  await new Promise(resolve => setTimeout(resolve, 5));
  controller.abort();
  await assert.rejects(aborted, { name: "AbortError" });
  assert.equal(downloadSignal.aborted, false);
  respond();
  assert.ok((await kept).url);
  assert.equal(requests.length, 1);

  const last = new AbortController();
  const alone = ploud.documents.objectUrl("d2", { signal: last.signal });
  await new Promise(resolve => setTimeout(resolve, 5));
  last.abort();
  await assert.rejects(alone, { name: "AbortError" });
  assert.equal(downloadSignal.aborted, true);
  assert.equal(active.size, 1);
});

test("closing stops the downloads in progress", async t => {
  const active = countUrls(t);
  const { ploud } = createClient([hang]);
  const result = ploud.documents.objectUrl("d1");
  await new Promise(resolve => setTimeout(resolve, 5));
  ploud.close();
  await assert.rejects(result, { code: "client_closed" });
  assert.equal(active.size, 0);
});

test("a failed download can be tried again", async t => {
  countUrls(t);
  const { ploud, requests } = createClient([failure(404, "content_not_found"), new Response("a")]);
  await assert.rejects(ploud.documents.objectUrl("d1"), { code: "content_not_found" });
  assert.ok((await ploud.documents.objectUrl("d1")).url);
  assert.equal(requests.length, 2);
});

test("six documents are downloaded at a time", async () => {
  let running = 0;
  let highest = 0;
  const { ploud, requests } = createClient([async () => {
    highest = Math.max(highest, ++running);
    await new Promise(resolve => setTimeout(resolve, 2));
    running--;
    return new Response("a");
  }]);
  const controller = new AbortController();
  const contents = Array.from({ length: 20 }, (_, index) => ploud.documents.content(`d${index}`));
  const waiting = ploud.documents.content("aborted", { signal: controller.signal });
  controller.abort();
  await assert.rejects(waiting, { name: "AbortError" });
  await Promise.all(contents);
  assert.equal(highest, 6);
  assert.equal(requests.length, 20);
});
