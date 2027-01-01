import { createPloudClient, NONE, PloudApiError, type PloudClient, type Wine } from "../src/ploud.js";

export async function useClient(file: File): Promise<void> {
  const ploud: PloudClient = createPloudClient({ baseUrl: "https://ploud.example.com", token: async () => "fake-token", language: "fr" });
  const wines: Wine[] = await ploud.wines.all({ region: NONE, vintage: [2018, 2019], isFavorite: true, include: ["orders"], inStock: true });
  const name: string | null = wines[0].name;
  const { object: wine } = await ploud.wines.create({ name: name ?? "Château Exemple", vintage: 2018, appellation: "2719" });

  const { object: changed } = await ploud.wines.update(wine, { note: 92, comments: null });

  if (changed !== null) {
    await ploud.documents.upload({ name: "Étiquette", parent: { type: "wine", id: wine.id }, usage: "image", file });
    await ploud.cellar.batch([
      { action: "update", type: "wine", id: wine.id, timestamp: wine.timestamp, data: { note: 92 } },
      { action: "create", type: "order", data: { wine: wine.id, consumptions: 1, occasion: "enjoy" } },
      { action: "create", type: "document", data: { name: "Fiche", parent: { type: "wine", id: wine.id }, content: file } },
      { action: "delete", type: "wine", id: wine.id, timestamp: wine.timestamp }
    ]);
  }

  const slot = await ploud.rackItems.get("ri1");
  await ploud.rackItems.update(slot, { wine: null, order: { occasion: "enjoy" } });

  const detail = await ploud.wines.get("w1");
  const documentId: string = detail.documents[0].id;
  const { url, release } = await ploud.documents.objectUrl(documentId);
  url.toUpperCase();
  release();

  const stats = await ploud.stats.wines({ groupBy: ["color"], sort: "bottles", limit: 5 });
  const bottles: number = stats.groups[0].bottles;
  bottles.toFixed();
  const color: unknown = stats.groups[0].color;
  String(color);

  for await (const page of ploud.orders.pages({ direction: "out", timeZone: "Europe/Paris" }, { signal: AbortSignal.timeout(1000) })) {
    page.items.map(order => order.amount);
  }

  const changes = await ploud.racks.duplicate("r1");

  for (const saved of changes.saved) {
    if (saved.type === "rackItem") {
      saved.data.row.toFixed();
    }
  }

  // @ts-expect-error
  await ploud.wines.list({ unknown: true });
  // @ts-expect-error
  await ploud.documents.update(slot, {});
  // @ts-expect-error
  await ploud.wines.create({ nom: "Exemple" });
  // @ts-expect-error
  await ploud.orders.list({ direction: "up" });

  try {
    await ploud.token.revoke();
  } catch (error) {
    if (error instanceof PloudApiError && error.code === "object_changed") {
      error.status.toFixed();
    }
  }
}
