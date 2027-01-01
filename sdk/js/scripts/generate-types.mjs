import { readFile, writeFile } from "node:fs/promises";
import openapiTS, { astToString } from "openapi-typescript";

const source = new URL("../../../docs/openapi-v2.yaml", import.meta.url);
const target = new URL("../src/schema.d.ts", import.meta.url);

export async function generateTypes() {
  const text = astToString(await openapiTS(source));
  return text.replace(/^ *\/\*\*[\s\S]*?\*\/\n/gm, "");
}

if (process.argv[1] === import.meta.filename) {
  const types = await generateTypes();
  const current = await readFile(target, "utf8").catch(() => null);

  if (types !== current) {
    await writeFile(target, types);
  }
}
