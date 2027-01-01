import assert from "node:assert/strict";
import { mkdtemp, readFile, rm, writeFile } from "node:fs/promises";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { after, test } from "node:test";
import { pathToFileURL } from "node:url";
import { parse } from "yaml";
import { openPage } from "./fake-page.mjs";

const baseUrl = process.env.PLOUD_URL;
const source = await fetch(new URL("v2/sdk/ploud.js", baseUrl));
assert.equal(source.status, 200);

const directory = await mkdtemp(join(tmpdir(), "ploud-sdk-"));
after(() => rm(directory, { recursive: true }));
const module = join(directory, "ploud.mjs");
await writeFile(module, await source.text());
const { createPloudClient, version } = await import(pathToFileURL(module));

const openapi = parse(await readFile(new URL("../../../docs/openapi-v2.yaml", import.meta.url), "utf8"));
const routes = Object.entries(openapi.paths).map(([path, operations]) => ({
  operations,
  pattern: new RegExp(`^${path.replace(/\{\w+\}/g, "[^/]+")}$`),
  isExact: !path.includes("{")
})).sort((left, right) => right.isExact - left.isExact);
const checked = new Set();
const SAVED_SCHEMAS = { wine: "WineDetail", tastingNoteTemplate: "Template" };

function resolve(schema) {
  return schema.$ref ? resolve(schema.$ref.slice(2).split("/").reduce((value, name) => value[name], openapi)) : schema;
}

function flatten(schema) {
  const { allOf = [], ...own } = resolve(schema);
  const parts = allOf.map(flatten);
  return {
    ...own,
    type: own.type ?? parts[0]?.type,
    properties: Object.assign({}, ...parts.map(part => part.properties), own.properties),
    required: [...parts.flatMap(part => part.required), ...own.required ?? []]
  };
}

function check(value, schema, path) {
  const { type, properties, required, nullable, items, additionalProperties, enum: values } = flatten(schema);

  if (value === null) {
    assert.ok(nullable, `${path} is null`);
    return;
  }

  if (values) {
    assert.ok(values.includes(value), `${path} is ${value}`);
  }

  if (type === "array") {
    assert.ok(Array.isArray(value), path);
    value.forEach((item, index) => check(item, items, `${path}[${index}]`));
  } else if (type === "object") {
    assert.equal(typeof value, "object", path);
    required.forEach(name => assert.ok(name in value, `${path}.${name} is missing`));

    for (const [name, item] of Object.entries(value)) {
      if (properties[name]) {
        check(item, properties[name], `${path}.${name}`);
      } else if (!path.includes(".groups[")) {
        assert.ok(additionalProperties, `${path}.${name} is not documented`);
      }
    }
  } else if (type) {
    assert.equal(typeof value, type === "integer" ? "number" : type, path);
  }
}

async function checkedFetch(url, init) {
  const response = await fetch(url, init);
  const { pathname } = new URL(url);
  const route = routes.find(({ pattern, operations }) => pattern.test(pathname) && operations[init.method.toLowerCase()]);

  if (!route) {
    return response;
  }

  const operation = route.operations[init.method.toLowerCase()];
  const documented = operation.responses[response.status];
  assert.ok(documented, `${init.method} ${pathname} answered ${response.status}: ${await response.clone().text()}`);
  const schema = resolve(documented).content?.["application/json"]?.schema;

  if (schema) {
    const body = await response.clone().json();
    check(body, schema, operation.operationId);

    for (const { type, data } of body.saved ?? []) {
      const name = SAVED_SCHEMAS[type] ?? `${type[0].toUpperCase()}${type.slice(1)}`;
      check({ translations: {}, ...data }, { allOf: [{ $ref: `#/components/schemas/${name}` }, { properties: { translations: {} } }] }, `${operation.operationId}.${type}`);
    }
  }

  if (response.ok) {
    checked.add(operation.operationId);
  }

  return response;
}

const ploud = createPloudClient({ baseUrl, token: "fake-token", language: "fr", fetch: checkedFetch });

test("the version is the one of the server", async () => {
  assert.equal((await ploud.server.sdkVersion()).version, version);
  assert.equal((await ploud.server.version()).version, `${version}.0`);
});

test("the token is described and renewed", async () => {
  assert.equal((await ploud.token.get()).access, "write");
  assert.equal((await ploud.token.renew()).expires, "2030-01-01T00:00:00Z");
});

test("the cellar and its statistics are read", async () => {
  assert.equal((await ploud.cellar.summary({ timeZone: "Europe/Paris" })).counts.wines, 3);
  assert.ok((await ploud.stats.wines({ groupBy: ["color", "country"] })).groups.length > 0);
  await ploud.stats.orders({ groupBy: "year", timeZone: "Europe/Paris" });
  await ploud.stats.racks({ groupBy: ["rack"] });
  await ploud.stats.tastingNotes({ groupBy: ["mood"] });
  assert.ok((await ploud.issues.all()).length > 0);
});

test("the lists follow the filters and the pages", async () => {
  assert.equal((await ploud.wines.list({ vintage: [2018, 2019], isFavorite: true })).totalItems, 1);
  assert.equal((await ploud.wines.list({ q: "chateau margaux", include: ["orders", "documents"] })).items[0].orders.length, 2);
  let count = 0;

  for await (const page of ploud.appellations.pages({ pageSize: 100 })) {
    count += page.items.length;
  }

  assert.equal((await ploud.appellations.all()).length, count);
  assert.ok(count > 200);
});

const CREATIONS = {
  countries: { name: "Pays" },
  regions: { name: "Région", country: "2584" },
  appellations: { name: "Appellation", region: "2686" },
  classifications: { name: "Classement" },
  colors: { name: "Orange", hex: "#ff8800" },
  grapes: { name: "Cépage" },
  bottleFormats: { name: "Format", volume: 1.5 },
  owners: { name: "Domaine", country: "2584" },
  vendors: { name: "Caviste", email: "vendor@example.com" },
  wines: { name: "Château Exemple", vintage: 2018, appellation: "2719" },
  racks: { name: "Casier", rows: 2, columns: 2, populateRackItems: true },
  orders: { wine: "w1", consumptions: 1, occasion: "enjoy" },
  tastingNotes: { name: "Note", wine: "w1", template: "expert", fields: { tsvisual: { tslimpidity: "tslimpidity1" } } }
};

for (const [type, fields] of Object.entries(CREATIONS)) {
  test(`${type} are created, read, changed and deleted`, async () => {
    const { object } = await ploud[type].create(fields);
    assert.ok(object);
    assert.equal((await ploud[type].get(object.id)).id, object.id);
    const changes = type === "orders" ? { comments: "Modifié" } : { name: "Modifié" };
    const { object: changed } = await ploud[type].update(object, changes);
    assert.equal(Object.values(changes)[0], changed[Object.keys(changes)[0]]);
    assert.equal((await ploud[type].update(changed, changes)).object, null);
    await assert.rejects(ploud[type].delete({ id: object.id, timestamp: 1 }), { code: "object_changed", status: 409 });
    const { deleted } = await ploud[type].delete(changed);
    assert.ok(deleted.some(({ id }) => id === object.id));
    await assert.rejects(ploud[type].create({ ...fields, id: object.id }), { code: "identifier_used" });
    await assert.rejects(ploud[type].get(object.id), { code: "object_not_found", status: 404 });
    assert.ok(Array.isArray(await ploud[type].all()));
  });
}

test("a rack is duplicated and its slots are used", async () => {
  const { object: rack } = await ploud.racks.duplicate("rack-a");
  assert.notEqual(rack.id, "rack-a");
  const { object: slot } = await ploud.rackItems.create({ rack: "rack-a", row: 0, column: 0 });
  const { object: filled } = await ploud.rackItems.update(slot, { wine: "w1" });
  assert.equal(filled.wine.id, "w1");
  await assert.rejects(ploud.rackItems.delete(filled), { code: "slot_occupied" });
  const { object: emptied } = await ploud.rackItems.update(filled, { wine: null, order: { occasion: "enjoy" } });
  await ploud.rackItems.delete(emptied);
  assert.ok((await ploud.rackItems.all()).length > 0);
  assert.equal((await ploud.rackItems.get("ri1")).id, "ri1");
});

test("a batch is applied entirely or not at all", async () => {
  const wine = await ploud.wines.get("w1");
  const operations = [
    { action: "update", type: "wine", id: wine.id, timestamp: wine.timestamp, data: { note: 80 } },
    { action: "create", type: "document", data: { name: "Lot", parent: { type: "wine", id: "w1" }, content: new Blob(["%PDF-1.7 test"]) } },
    { action: "create", type: "order", data: { wine: "unknown", consumptions: 1 } }
  ];
  await assert.rejects(ploud.cellar.batch(operations), { code: "invalid_parameter", operation: 2, parameter: "data.wine" });
  assert.equal((await ploud.wines.get("w1")).note, wine.note);
  const { saved } = await ploud.cellar.batch(operations.slice(0, 2));
  assert.deepEqual(saved.map(({ type }) => type).sort(), ["document", "wine"]);
  await assert.rejects(ploud.cellar.batch(operations.slice(0, 1)), { code: "object_changed", operation: 0 });
});

test("a document is sent, read and deleted", async () => {
  const bytes = "%PDF-1.7 document";
  const parent = { type: "wine", id: "w1" };
  const { object: uploaded } = await ploud.documents.upload({ name: "Fiche", parent, file: new Blob([bytes], { type: "application/pdf" }) });
  assert.equal(uploaded.name, "Fiche.pdf");
  assert.equal(await (await ploud.documents.content(uploaded.id)).blob.text(), bytes);
  const { url, release } = await ploud.documents.objectUrl(uploaded.id);
  assert.equal(await (await fetch(url)).text(), bytes);
  await ploud.documents.delete(uploaded);
  release();
  await assert.rejects(ploud.documents.objectUrl(uploaded.id), { code: "object_not_found" });

  const { object: created } = await ploud.documents.create({ name: "Texte", parent, contentType: "text/plain", content: new Blob(["texte"]) });
  assert.equal((await ploud.documents.get(created.id)).type, "text");
  assert.equal((await ploud.documents.content("svg")).contentType, "application/octet-stream");
  assert.ok((await ploud.documents.all({ parent: "w1" })).length > 0);
});

test("the sheet templates are managed", async () => {
  const fields = [{ t: 1, f: [{ t: 65552, l: "tsdate" }, { t: 67586, l: "tsplace" }] }];
  assert.equal((await ploud.tastingNoteTemplates.create({ name: "quick", fields })).object.name, "quick");
  assert.equal((await ploud.tastingNoteTemplates.get("quick")).isBuiltIn, false);
  assert.ok((await ploud.tastingNoteTemplates.list()).items.length > 2);
  assert.deepEqual((await ploud.tastingNoteTemplates.delete("quick")).deleted, [{ type: "tastingNoteTemplate", id: "quick" }]);
});

test("the texts follow the language", async () => {
  assert.equal((await ploud.translations.get()).translations.tslimpidity, "fr");
  assert.equal((await ploud.translations.get("en")).translations.tslimpidity, "en");
  assert.deepEqual((await ploud.translations.languages()).items.map(({ code }) => code).sort(), ["en", "fr"]);
});

test("the file is optimized", async () => {
  assert.ok((await ploud.cellar.optimize()).size.after > 0);
});

test("signing in gives a token that the server accepts", async () => {
  const page = openPage("https://front.example/cellar?tab=wines#list");

  try {
    const ploc = { ploud_token: "fake-token", access: "write", expires: "2100-01-01T00:00:00Z", server: baseUrl };
    const client = createPloudClient({ baseUrl, fetch: (url, init) => url === "https://api.PLOC.co/v1/sdk/token" ? Response.json(ploc) : checkedFetch(url, init) });
    assert.equal(await client.auth.complete(), null);
    await client.auth.signIn({ access: "write" });
    const query = new URL(page.assigned).searchParams;
    page.location.href = `${query.get("redirect_uri")}#code=fake-code&state=${query.get("state")}`;
    assert.equal((await client.auth.complete()).access, "write");
    assert.equal(page.location.href, "https://front.example/cellar?tab=wines#list");
    assert.equal((await client.token.get()).access, "write");
  } finally {
    page.close();
  }
});

test("the token is revoked last, after every route has been checked", async () => {
  await ploud.token.revoke();
  await assert.rejects(ploud.cellar.summary(), { code: "client_closed" });
  await assert.rejects(createPloudClient({ baseUrl, token: "fake-token" }).cellar.summary(), { status: 401 });
  const expected = Object.values(openapi.paths).flatMap(path => Object.values(path)).map(operation => operation.operationId).filter(id => id && id !== "getSdk");
  assert.deepEqual([...checked].sort(), expected.sort());
});
