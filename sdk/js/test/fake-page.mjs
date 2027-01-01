export function openPage(href, storage = createStorage()) {
  const page = {
    assigned: null,
    storage,
    location: { href, assign: url => { page.assigned = url; } },
    close: () => {
      for (const name of ["location", "history", "sessionStorage"]) {
        delete globalThis[name];
      }
    }
  };
  const history = { state: null, replaceState: (_, __, url) => { page.location.href = url; } };

  for (const [name, value] of Object.entries({ location: page.location, history, sessionStorage: storage })) {
    Object.defineProperty(globalThis, name, { value, configurable: true });
  }

  return page;
}

export function createStorage() {
  const items = new Map();
  return {
    items,
    getItem: key => items.get(key) ?? null,
    setItem: (key, value) => items.set(key, value),
    removeItem: key => items.delete(key)
  };
}
