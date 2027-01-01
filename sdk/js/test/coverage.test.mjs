import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
import { test } from "node:test";
import { fileURLToPath } from "node:url";
import ts from "typescript";
import { parse } from "yaml";
import { generateTypes } from "../scripts/generate-types.mjs";
import * as sdk from "../src/ploud.js";
import { createClient, json } from "./fake-server.mjs";

const ID = "identifier";
const EXCLUDED = ["GET /v2/sdk/ploud.js"];
const OUTSIDE_V2 = ["GET /version"];
const METHODS = ["get", "post", "put", "patch", "delete"];

const target = { id: ID, timestamp: 1 };
const file = new Blob(["file"]);
const ARGUMENTS = {
  get: [ID],
  create: [{ name: ID }],
  update: [target, {}],
  delete: [target],
  duplicate: [ID],
  upload: [{ file }],
  content: [ID],
  objectUrl: [ID],
  batch: [[]],
  "tastingNoteTemplates.delete": [ID],
  "token.get": [],
  "translations.get": ["fr"]
};

const openapi = parse(await readFile(new URL("../../../docs/openapi-v2.yaml", import.meta.url), "utf8"));
const documented = Object.entries(openapi.paths).flatMap(([path, operations]) => METHODS
  .filter(method => operations[method])
  .map(method => ({
    route: `${method.toUpperCase()} ${path}`,
    isAnonymous: operations[method].security?.length === 0
  })))
  .filter(({ route }) => !EXCLUDED.includes(route));

function listMethods(client) {
  return Object.entries(client).flatMap(([space, methods]) => typeof methods === "function"
    ? [space]
    : Object.keys(methods).map(name => `${space}.${name}`));
}

async function call(name) {
  const page = { items: [], page: 1, pageSize: 200, totalItems: 0, totalPages: 0, saved: [], deleted: [] };
  const { ploud, requests } = createClient([json(page)]);
  const [space, method] = name.split(".");
  const result = await ploud[space][method](...ARGUMENTS[name] ?? ARGUMENTS[method] ?? []);

  if (method === "pages") {
    await result.next();
  }

  assert.equal(requests.length, 1, name);
  const [{ method: verb, url, headers }] = requests;
  return {
    route: `${verb} ${url.pathname.replace(ID, url.pathname.includes("templates") ? "{name}" : "{id}")}`,
    isAnonymous: headers.Authorization === undefined
  };
}

test("every route of the API has a method, with the right token rule", async () => {
  const called = new Map();

  for (const name of listMethods(createClient().ploud).filter(name => name !== "close" && !name.startsWith("auth."))) {
    const { route, isAnonymous } = await call(name);
    called.set(route, isAnonymous);
  }

  for (const route of OUTSIDE_V2) {
    assert.equal(called.get(route), true, route);
    called.delete(route);
  }

  assert.deepEqual(
    Object.fromEntries([...called].sort()),
    Object.fromEntries(documented.map(({ route, isAnonymous }) => [route, isAnonymous]).sort()));
});

test("the types describe exactly the methods and the exports of the module", () => {
  const path = fileURLToPath(new URL("../src/ploud.d.ts", import.meta.url));
  const program = ts.createProgram([path], { strict: true, module: ts.ModuleKind.NodeNext, moduleResolution: ts.ModuleResolutionKind.NodeNext });
  const checker = program.getTypeChecker();
  const exported = checker.getExportsOfModule(checker.getSymbolAtLocation(program.getSourceFile(path)));
  const values = exported.filter(symbol => symbol.flags & ts.SymbolFlags.Value).map(symbol => symbol.name);
  const client = checker.getDeclaredTypeOfSymbol(exported.find(symbol => symbol.name === "PloudClient"));
  const methods = client.getProperties().flatMap(space => {
    const type = checker.getTypeOfSymbol(space);
    return type.getCallSignatures().length > 0 ? [space.name] : type.getProperties().map(method => `${space.name}.${method.name}`);
  });

  assert.deepEqual(values.sort(), Object.keys(sdk).sort());
  assert.deepEqual(methods.sort(), listMethods(createClient().ploud).sort());
});

test("the generated types are up to date", async () => {
  assert.equal(await readFile(new URL("../src/schema.d.ts", import.meta.url), "utf8"), await generateTypes());
});

for (const language of ["en", "fr"]) {
  test(`the examples of the guide in ${language} match the types`, async () => {
    const guide = await readFile(new URL(`../../../docs/${language}/sdk-js.md`, import.meta.url), "utf8");
    const examples = [...guide.matchAll(/```js\n([\s\S]*?)```/g)].map(match => match[1].replaceAll("https://ploud.example.com/v2/sdk/ploud.js", "../src/ploud.js"));
    const imports = [...new Set(examples.flatMap(example => example.match(/^import .*$/gm) ?? []))];
    const text = [
      ...imports,
      "declare const input: { files: FileList };",
      "declare const img: HTMLImageElement;",
      "declare const button: HTMLButtonElement;",
      "declare function signIn(): Promise<string>;",
      ...examples.map(example => example.replace(/^import .*$/gm, "")),
    ].join("\n");
    const path = fileURLToPath(new URL("guide.mts", import.meta.url)).replaceAll("\\", "/");
    const options = {
      strict: true, noEmit: true, types: [], target: ts.ScriptTarget.ES2022, lib: ["lib.es2022.d.ts", "lib.dom.d.ts", "lib.dom.iterable.d.ts"],
      module: ts.ModuleKind.NodeNext, moduleResolution: ts.ModuleResolutionKind.NodeNext
    };
    const host = ts.createCompilerHost(options);
    const { getSourceFile, fileExists } = host;
    host.fileExists = name => name === path || fileExists(name);
    host.getSourceFile = (name, ...rest) => name === path ? ts.createSourceFile(name, text, options.target) : getSourceFile(name, ...rest);
    const messages = ts.getPreEmitDiagnostics(ts.createProgram([path], options, host)).map(({ messageText }) => ts.flattenDiagnosticMessageText(messageText, "\n"));
    assert.ok(examples.length >= 6);
    assert.deepEqual(messages, []);
  });
}

test("the package has the version of the module", async () => {
  const { version } = JSON.parse(await readFile(new URL("../package.json", import.meta.url), "utf8"));
  assert.equal(version, sdk.version);
});
