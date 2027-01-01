export const version = "2.0.0";

export const NONE = "none";

const SCRIPT_PATH = "/v2/sdk/ploud.js";
const LANGUAGE_HEADER = "x-ploc-language";
const TIMEOUT = 30_000;
const LONG_TIMEOUT = 120_000;
const MAX_TIMEOUT = 2 ** 31 - 1;
const RETRY_DELAYS = [500, 1_500];
const MAX_PAGE_SIZE = 200;
const MAX_RESTARTS = 3;
const MAX_DOWNLOADS = 6;
const MAX_IDLE_DOCUMENTS = 100;
const MAX_IDLE_SIZE = 100 * 1024 * 1024;
const MAX_DOCUMENT_SIZE = 20 * 1024 * 1024;
const BASE64_CHUNK = 0x8000;
const SIGN_IN_URL = "https://api.PLOC.co/v1/sdk/auth";
const SIGN_IN_TOKEN_URL = "https://api.PLOC.co/v1/sdk/token";
const SIGN_IN_STATE = "ploud-";
const SIGN_IN_REFUSALS = { 400: "code_refused", 503: "sign_in_unavailable" };

const TYPES = {
  wines: { path: "wines", singular: "wine" },
  racks: { path: "racks", singular: "rack" },
  rackItems: { path: "rack-items", singular: "rackItem" },
  tastingNotes: { path: "tasting-notes", singular: "tastingNote" },
  orders: { path: "orders", singular: "order" },
  documents: { path: "documents", singular: "document" },
  countries: { path: "countries", singular: "country" },
  regions: { path: "regions", singular: "region" },
  appellations: { path: "appellations", singular: "appellation" },
  classifications: { path: "classifications", singular: "classification" },
  colors: { path: "colors", singular: "color" },
  grapes: { path: "grapes", singular: "grape" },
  bottleFormats: { path: "bottle-formats", singular: "bottleFormat" },
  owners: { path: "owners", singular: "owner" },
  vendors: { path: "vendors", singular: "vendor" }
};

export class PloudError extends Error {
  constructor(message, { code = null, method = null, path = null, cause } = {}) {
    super(message, cause === undefined ? undefined : { cause });
    this.name = new.target.name;
    this.code = code;
    this.method = method;
    this.path = path;
  }
}

export class PloudApiError extends PloudError {
  constructor(status, body, { method, path }) {
    const code = textOrNull(body?.error);
    super(`PLOUD answered ${status}${code === null ? "" : ` (${code})`} to ${method} ${path}`, { code, method, path });
    this.status = status;
    this.parameter = textOrNull(body?.parameter);
    this.operation = numberOrNull(body?.operation);
    this.count = numberOrNull(body?.count);
  }
}

export class PloudNetworkError extends PloudError {
  constructor(message, { method, path, outcome, objectId, cause }) {
    super(message, { method, path, cause });
    this.outcome = outcome;
    this.objectId = objectId;
  }
}

export class PloudTimeoutError extends PloudNetworkError {}

export function createPloudClient(options = {}) {
  const transport = new Transport(options);
  const session = new Session(transport, options);
  const documents = new DocumentCache(transport);
  const translations = new Map();

  async function read(path, query, options) {
    return transport.send({ method: "GET", path, query }, options);
  }

  async function write(request, options) {
    const changes = await transport.send(request, options);
    documents.forget(changes.deleted);
    return changes;
  }

  async function writeObject(request, type, id, options) {
    const changes = await write(request, options);
    const saved = changes.saved.find(item => item.type === type && (id === null || (item.data.id ?? item.data.name) === id));
    return { ...changes, object: saved?.data ?? null };
  }

  function createList(path) {
    const list = (query, options) => read(path, query, options);
    return {
      list,
      all: (query, options) => readAll(list, query, options),
      pages: (query, options) => readPages(list, query, options)
    };
  }

  function createType({ path: name, singular }) {
    const path = `/v2/cellar/${name}`;
    return {
      ...createList(path),
      get: async (id, options) => read(`${path}/${encodeSegment(id)}`, undefined, options),
      create: async (fields, options) => {
        const body = withIdentifier(fields);
        return writeObject({ method: "POST", path, body, objectId: body.id }, singular, body.id, options);
      },
      update: async (target, changes, options) => {
        const { id, timestamp } = target;
        return writeObject({
          method: "PATCH",
          path: `${path}/${encodeSegment(id)}`,
          body: { ...changes, timestamp },
          objectId: id
        }, singular, id, options);
      },
      delete: async (target, options) => {
        const { id, timestamp } = target;
        return writeObject({
          method: "DELETE",
          path: `${path}/${encodeSegment(id)}`,
          query: { timestamp },
          objectId: id
        }, singular, id, options);
      }
    };
  }

  const types = Object.fromEntries(Object.entries(TYPES).map(([name, type]) => [name, createType(type)]));
  const documentsPath = "/v2/cellar/documents";
  const templatesPath = "/v2/cellar/tasting-note-templates";
  const { update: _, ...documentMethods } = types.documents;

  function close() {
    transport.close();
    documents.close();
    translations.clear();
  }

  return {
    ...types,
    racks: {
      ...types.racks,
      duplicate: async (id, options) => writeObject({
        method: "POST",
        path: `/v2/cellar/racks/${encodeSegment(id)}/duplicate`,
        isReplayable: false
      }, "rack", null, options)
    },
    documents: {
      ...documentMethods,
      create: async (fields, options) => {
        const body = withIdentifier(await encodeContent(fields));
        return writeObject({ method: "POST", path: documentsPath, body, objectId: body.id, isLong: true }, "document", body.id, options);
      },
      upload: async ({ file, ...fields }, options) => {
        if (!(file instanceof Blob)) {
          throw new TypeError("file must be a Blob or a File");
        }

        checkSize(file);
        const data = withIdentifier(fields);
        const form = new FormData();
        form.append("data", JSON.stringify(data));
        form.append("file", file);
        return writeObject({ method: "POST", path: documentsPath, body: form, objectId: data.id, isLong: true }, "document", data.id, options);
      },
      content: async (id, options) => transport.download(id, options),
      objectUrl: async (id, options) => documents.acquire(id, options)
    },
    cellar: {
      summary: (query, options) => read("/v2/cellar", query, options),
      batch: async (operations, options) => {
        const body = { operations: await prepareBatch(operations) };
        return write({ method: "POST", path: "/v2/cellar/batch", body, isLong: true }, options);
      },
      optimize: options => transport.send({ method: "POST", path: "/v2/cellar/optimize", isReplayable: false, isLong: true }, options)
    },
    stats: {
      wines: (query, options) => read("/v2/cellar/stats/wines", query, options),
      orders: (query, options) => read("/v2/cellar/stats/orders", query, options),
      racks: (query, options) => read("/v2/cellar/stats/racks", query, options),
      tastingNotes: (query, options) => read("/v2/cellar/stats/tasting-notes", query, options)
    },
    issues: createList("/v2/cellar/issues"),
    tastingNoteTemplates: {
      list: (query, options) => read(templatesPath, query, options),
      get: async (name, options) => read(`${templatesPath}/${encodeSegment(name)}`, undefined, options),
      create: async (template, options) => writeObject({
        method: "POST",
        path: templatesPath,
        body: template,
        objectId: template.name
      }, "tastingNoteTemplate", template.name, options),
      delete: async (name, options) => writeObject({
        method: "DELETE",
        path: `${templatesPath}/${encodeSegment(name)}`,
        objectId: name
      }, "tastingNoteTemplate", name, options)
    },
    translations: {
      get: async (language, options) => {
        const requested = language ?? options?.language ?? transport.language;
        const key = requested ?? "";
        transport.checkOpen();
        if (!translations.has(key)) {
          const texts = await transport.send({
            method: "GET",
            path: "/v2/translations",
            query: { language: requested },
            isAnonymous: true
          }, options);
          translations.set(key, texts);
        }
        return translations.get(key);
      },
      languages: options => transport.send({ method: "GET", path: "/v2/translations/languages", isAnonymous: true }, options)
    },
    auth: {
      signIn: async options => session.signIn(options),
      complete: async options => session.complete(options)
    },
    token: {
      get: options => read("/v2/token", undefined, options),
      renew: async options => {
        const result = await transport.send({ method: "POST", path: "/v2/token/renew" }, options);
        session.extend(result.expires);
        return result;
      },
      revoke: async options => {
        try {
          const result = await transport.send({ method: "POST", path: "/v2/token/revoke", isFinal: true }, options);
          session.forget();
          close();
          return result;
        } catch (error) {
          if (error instanceof PloudApiError && error.status === 401) {
            close();
          }

          throw error;
        }
      }
    },
    server: {
      version: options => transport.send({ method: "GET", path: "/version", isAnonymous: true }, options),
      sdkVersion: options => transport.send({ method: "GET", path: "/v2/sdk/version", isAnonymous: true }, options)
    },
    close
  };
}

class Transport {
  #baseUrl;
  #token;
  #onUnauthorized;
  #retry;
  #timeout;
  #fetch;
  #refresh = null;
  #isClosed = false;
  #onRefused = null;
  #downloads = new Limiter(MAX_DOWNLOADS);

  constructor({ baseUrl = findBaseUrl(), token, onUnauthorized, language, retry = RETRY_DELAYS.length, timeout = TIMEOUT, fetch }) {
    this.#baseUrl = parseBaseUrl(baseUrl);
    this.#token = token;
    this.#onUnauthorized = onUnauthorized;
    this.#retry = retry;
    this.#timeout = timeout;
    this.#fetch = fetch ?? ((url, init) => globalThis.fetch(url, init));
    this.language = language;
  }

  get baseUrl() {
    return this.#baseUrl;
  }

  manageToken(token, onRefused) {
    this.#token = token;
    this.#onRefused = onRefused;
  }

  close() {
    this.#isClosed = true;
  }

  checkOpen() {
    if (this.#isClosed) {
      throw closedError();
    }
  }

  async download(id, options = {}) {
    const path = `/v2/cellar/documents/${encodeSegment(id)}/content`;
    const release = await this.#downloads.enter(options.signal);
    try {
      return await this.send({ method: "GET", path, isLong: true, read: readBlob }, options);
    } finally {
      release();
    }
  }

  async send(request, options = {}) {
    this.checkOpen();
    const { method, path, isAnonymous = false, isReplayable = true, isFinal = false } = request;
    const { signal } = options;
    const url = request.url ?? `${this.#baseUrl}${path}${createQuery(request.query)}`;
    const body = request.body === undefined || request.body instanceof FormData ? request.body : JSON.stringify(request.body);
    const timeout = options.timeout ?? (request.isLong ? Math.max(LONG_TIMEOUT, this.#timeout) : this.#timeout);
    let token = isAnonymous ? null : await this.#readToken(signal);
    let isRefreshed = false;

    for (let attempt = 0; ; ) {
      signal?.throwIfAborted();
      this.checkOpen();
      const headers = this.#createHeaders(token, body, isAnonymous ? undefined : options.language ?? this.language);
      let failure;

      try {
        return await this.#fetchOnce(url, { method, headers, body }, request, timeout, signal);
      } catch (error) {
        failure = error;
      }

      if (failure instanceof PloudApiError && failure.status === 401 && !isAnonymous) {
        this.#onRefused?.(token);
      }

      if (failure instanceof PloudApiError && failure.status === 401 && !isAnonymous && !isFinal && !this.#isClosed && this.#onUnauthorized) {
        const refreshed = isRefreshed ? null : await untilAborted(this.#refreshToken(token), signal);

        if (refreshed === null) {
          this.#forgetRefresh(token);
          throw failure;
        }

        token = refreshed;
        isRefreshed = true;
        continue;
      }

      if (attempt >= this.#retry || !canRetry(failure, method, isReplayable)) {
        throw failure;
      }

      await sleep(RETRY_DELAYS[Math.min(attempt, RETRY_DELAYS.length - 1)] * (0.75 + Math.random() / 2), signal);
      attempt++;
    }
  }

  async #fetchOnce(url, init, request, timeout, signal) {
    const { method, path, objectId = null, read = readJson } = request;
    const controller = new AbortController();
    const abort = () => controller.abort(signal.reason);
    const details = { method, path, outcome: method === "GET" ? null : "unknown", objectId: method === "GET" ? null : objectId };
    let isTimedOut = false;
    const timer = setTimeout(() => {
      isTimedOut = true;
      controller.abort();
    }, Math.min(timeout, MAX_TIMEOUT));
    signal?.addEventListener("abort", abort, { once: true });

    try {
      const response = await this.#fetch(url, {
        ...init,
        signal: controller.signal,
        credentials: "omit",
        cache: "no-store",
        referrerPolicy: "no-referrer",
        redirect: "error"
      });

      if (!response.ok) {
        const body = await readError(response);
        const error = new PloudApiError(response.status, body, request);
        fromPloud.set(error, body !== null);
        throw error;
      }

      return await read(response);
    } catch (error) {
      if (error instanceof PloudApiError) {
        throw error;
      }

      if (signal?.aborted) {
        throw signal.reason;
      }

      if (isTimedOut) {
        throw new PloudTimeoutError(`No answer to ${method} ${path} after ${timeout} ms`, details);
      }

      throw new PloudNetworkError(
        `No readable answer to ${method} ${path}: the server is unreachable, the address is wrong or a proxy blocked the request`,
        { ...details, cause: error });
    } finally {
      clearTimeout(timer);
      signal?.removeEventListener("abort", abort);
    }
  }

  #createHeaders(token, body, language) {
    const headers = {};

    if (token !== null) {
      headers.Authorization = `Bearer ${token}`;
    }

    if (typeof body === "string") {
      headers["Content-Type"] = "application/json";
    }

    if (language !== undefined) {
      headers[LANGUAGE_HEADER] = checkLanguage(language);
    }

    return headers;
  }

  async #readToken(signal) {
    const token = typeof this.#token === "function" ? await untilAborted(Promise.resolve(this.#token()), signal) : this.#token;
    return checkToken(token);
  }

  #refreshToken(token) {
    if (this.#refresh?.token !== token) {
      const refresh = { token, promise: this.#renewToken() };
      this.#refresh = refresh;
      refresh.promise.then(
        refreshed => {
          refresh.refreshed = refreshed;
          if ((refreshed === null || refreshed === token) && this.#refresh === refresh) {
            this.#refresh = null;
          }
        },
        () => {
          if (this.#refresh === refresh) {
            this.#refresh = null;
          }
        });
    }

    return this.#refresh.promise;
  }

  async #renewToken() {
    const token = checkToken(await this.#onUnauthorized());

    if (token !== null && typeof this.#token !== "function") {
      this.#token = token;
    }

    return token;
  }

  #forgetRefresh(token) {
    if (this.#refresh?.refreshed === token) {
      this.#refresh = null;
    }
  }
}

const fromPloud = new WeakMap();

class Session {
  #transport;
  #storage;
  #isManaged;
  #completion = null;

  constructor(transport, { token, storage }) {
    this.#transport = transport;
    this.#isManaged = token === undefined;
    this.#storage = this.#isManaged ? storage ?? findStorage() : null;
    const saved = this.#read();

    if (saved !== null) {
      this.#use(saved.token);
    }
  }

  async signIn({ access = "read", returnUrl = globalThis.location?.href } = {}) {
    this.#check();
    const page = new URL(globalThis.location.href);
    const url = new URL(returnUrl, page);

    if (url.origin !== page.origin) {
      throw new TypeError("returnUrl must be on the same site as the page");
    }

    if (url.protocol !== "https:") {
      throw new TypeError("PLOC only accepts pages in https: use the token option during development");
    }

    if (access !== "read" && access !== "write") {
      throw new TypeError("access must be read or write");
    }

    removeAnswer(url);
    const { hash } = url;
    url.hash = "";
    const state = `${SIGN_IN_STATE}${createSecret()}`;
    const verifier = createSecret();
    const challenge = encodeBase64Url(new Uint8Array(await crypto.subtle.digest("SHA-256", new TextEncoder().encode(verifier))));
    this.#storage.setItem(this.#key("signin"), JSON.stringify({ state, verifier, hash, redirectUri: url.href }));
    globalThis.location.assign(`${SIGN_IN_URL}${createQuery({ redirect_uri: url.href, state, access, challenge })}`);
  }

  async complete({ signal, timeout } = {}) {
    this.#check();
    signal?.throwIfAborted();
    this.#completion ??= this.#complete({ timeout }).finally(() => {
      this.#completion = null;
    });
    return untilAborted(this.#completion, signal);
  }

  extend(expires) {
    const saved = this.#read();

    if (saved !== null) {
      this.#write({ ...saved, expires });
    }
  }

  forget(token) {
    if (this.#storage !== null && (token === undefined || this.#read()?.token === token)) {
      this.#storage.removeItem(this.#key("session"));
    }
  }

  async #complete(options) {
    const url = new URL(globalThis.location.href);
    const answer = removeAnswer(url);

    if (answer === null) {
      return describeSession(this.#read());
    }

    const pending = parseObject(this.#storage.getItem(this.#key("signin")));
    const isExpected = pending !== null && pending.state === answer.get("state");

    if (isExpected) {
      this.#storage.removeItem(this.#key("signin"));
      url.hash = pending.hash;
    }

    globalThis.history.replaceState(globalThis.history.state, "", url.href);

    if (!isExpected) {
      const saved = this.#read();

      if (saved !== null) {
        return describeSession(saved);
      }

      throw new PloudError("This sign-in was not started by this page", { code: "sign_in_mismatch" });
    }

    const code = answer.get("code");

    if (code === null) {
      throw signInError(answer.get("error") === "access_denied" ? "access_denied" : "sign_in_failed");
    }

    const { token, server, ...session } = await this.#redeem({ Code: code, Verifier: pending.verifier, Redirect_Uri: pending.redirectUri }, options);

    if (!isSameServer(server, this.#transport.baseUrl)) {
      throw signInError("wrong_server", { server });
    }

    this.#write({ token, ...session });
    this.#use(token);
    return describeSession(session);
  }

  async #redeem(body, options) {
    let answer;

    try {
      answer = await this.#transport.send({
        method: "POST",
        path: new URL(SIGN_IN_TOKEN_URL).pathname,
        url: SIGN_IN_TOKEN_URL,
        body,
        isAnonymous: true,
        isReplayable: false
      }, options);
    } catch (error) {
      if (error instanceof PloudApiError) {
        throw signInError(SIGN_IN_REFUSALS[error.status] ?? "sign_in_failed", { cause: error });
      }

      throw error;
    }

    const { ploud_token: token, access, expires, server } = answer ?? {};

    if (typeof token !== "string" || !/^[\x21-\x7e]+$/.test(token) || !["read", "write"].includes(access) || !isDate(expires) || typeof server !== "string") {
      throw signInError("sign_in_failed");
    }

    return { token, access, expires, server };
  }

  #use(token) {
    this.#transport.manageToken(token, refused => this.forget(refused));
  }

  #check() {
    this.#transport.checkOpen();

    if (!this.#isManaged) {
      throw new TypeError("Sign-in needs a client without the token option");
    }

    if (!globalThis.location || !globalThis.history || this.#storage === null) {
      throw new TypeError("Sign-in needs a web page and its sessionStorage");
    }
  }

  #read() {
    const saved = this.#storage === null ? null : parseObject(this.#storage.getItem(this.#key("session")));

    if (saved === null || typeof saved.token !== "string" || !(Date.parse(saved.expires) > Date.now())) {
      this.#storage?.removeItem(this.#key("session"));
      return null;
    }

    return saved;
  }

  #write(session) {
    this.#storage.setItem(this.#key("session"), JSON.stringify(session));
  }

  #key(name) {
    return `ploud:${this.#transport.baseUrl}:${name}`;
  }
}

class DocumentCache {
  #transport;
  #entries = new Map();

  constructor(transport) {
    this.#transport = transport;
  }

  async acquire(id, { signal, timeout } = {}) {
    this.#transport.checkOpen();
    signal?.throwIfAborted();
    const entry = this.#entries.get(id) ?? this.#load(id, timeout);
    entry.references++;
    let isReleased = false;
    const release = () => {
      if (!isReleased) {
        isReleased = true;
        this.#release(entry);
      }
    };

    try {
      return { url: await untilAborted(entry.promise, signal), release };
    } catch (error) {
      release();
      throw error;
    }
  }

  forget(deleted) {
    for (const { type, id } of deleted) {
      const entry = type === "document" ? this.#entries.get(id) : undefined;

      if (entry) {
        this.#entries.delete(id);
        entry.isForgotten = true;

        if (entry.references === 0) {
          revoke(entry);
        }
      }
    }
  }

  close() {
    for (const entry of this.#entries.values()) {
      entry.controller.abort(closedError());
      revoke(entry);
    }

    this.#entries.clear();
  }

  #load(id, timeout) {
    const entry = { id, references: 0, url: null, size: 0, isForgotten: false, controller: new AbortController() };
    entry.promise = this.#download(entry, timeout);
    entry.promise.catch(() => this.#remove(entry));
    this.#entries.set(id, entry);
    return entry;
  }

  async #download(entry, timeout) {
    const { blob } = await this.#transport.download(entry.id, { signal: entry.controller.signal, timeout });

    entry.controller.signal.throwIfAborted();
    entry.size = blob.size;
    entry.url = URL.createObjectURL(blob);
    return entry.url;
  }

  #release(entry) {
    entry.references--;

    if (entry.references > 0) {
      return;
    }

    if (entry.isForgotten) {
      entry.controller.abort();
      revoke(entry);
      return;
    }

    if (entry.url === null) {
      this.#remove(entry);
      entry.controller.abort();
      return;
    }

    if (this.#remove(entry)) {
      this.#entries.set(entry.id, entry);
      this.#evict();
    }
  }

  #remove(entry) {
    return this.#entries.get(entry.id) === entry && this.#entries.delete(entry.id);
  }

  #evict() {
    const idle = [...this.#entries.values()].filter(entry => entry.references === 0);

    let count = idle.length;
    let size = idle.reduce((total, entry) => total + entry.size, 0);

    for (const entry of idle) {
      if (count <= MAX_IDLE_DOCUMENTS && size <= MAX_IDLE_SIZE) {
        return;
      }

      count--;
      size -= entry.size;
      this.#entries.delete(entry.id);
      revoke(entry);
    }
  }
}

class Limiter {
  #available;
  #waiting = [];

  constructor(count) {
    this.#available = count;
  }

  async enter(signal) {
    signal?.throwIfAborted();

    if (this.#available > 0) {
      this.#available--;
    } else {
      await new Promise((resolve, reject) => {
        const abort = () => {
          this.#waiting.splice(this.#waiting.indexOf(next), 1);
          reject(signal.reason);
        };
        const next = () => {
          signal?.removeEventListener("abort", abort);
          resolve();
        };
        this.#waiting.push(next);
        signal?.addEventListener("abort", abort, { once: true });
      });
    }

    return () => {
      const next = this.#waiting.shift();

      if (next) {
        next();
      } else {
        this.#available++;
      }
    };
  }
}

async function readAll(list, query, options) {
  for (let restart = 0; ; restart++) {
    try {
      const items = new Map();

      for await (const page of readPages(list, { ...query, pageSize: MAX_PAGE_SIZE }, options)) {
        for (const item of page.items) {
          items.set(item.id ?? items.size, item);
        }
      }

      return [...items.values()];
    } catch (error) {
      if (error?.code !== "list_changed" || restart >= MAX_RESTARTS) {
        throw error;
      }
    }
  }
}

async function* readPages(list, query, options) {
  let totalItems = null;

  for (let number = 1, totalPages = 1; number <= totalPages; number++) {
    const page = await list({ pageSize: MAX_PAGE_SIZE, ...query, page: number }, options);

    if (totalItems !== null && page.totalItems !== totalItems) {
      throw new PloudError("The list changed while it was being read", { code: "list_changed" });
    }

    ({ totalItems, totalPages } = page);
    yield page;
  }
}

function closedError() {
  return new PloudError("The PLOUD client is closed", { code: "client_closed" });
}

function canRetry(error, method, isReplayable) {
  if (error instanceof PloudTimeoutError) {
    return false;
  }

  if (error instanceof PloudNetworkError) {
    return method === "GET";
  }

  return error instanceof PloudApiError
    && error.status === 503
    && (method === "GET" || (isReplayable && fromPloud.get(error) === true));
}

async function readJson(response) {
  return JSON.parse(await response.text());
}

async function readBlob(response) {
  const contentType = response.headers.get("Content-Type") ?? "application/octet-stream";
  return { blob: new Blob([await response.arrayBuffer()], { type: contentType }), contentType };
}

async function readError(response) {
  const text = await response.text();

  try {
    const body = JSON.parse(text);
    return body?.status === "error" ? body : null;
  } catch {
    return null;
  }
}

function createQuery(query = {}) {
  const parameters = new URLSearchParams();

  for (const [name, value] of Object.entries(query)) {
    if (value === null) {
      throw new TypeError(`"${name}" is null: use NONE for a missing value`);
    }

    if (Array.isArray(value) && value.some(item => String(item).includes(","))) {
      throw new TypeError(`A value of "${name}" contains a comma, which separates values`);
    }

    if (value !== undefined) {
      parameters.set(name, String(value));
    }
  }

  const text = parameters.toString();
  return text === "" ? "" : `?${text}`;
}

function encodeSegment(value) {
  if (typeof value !== "string" || value === "" || value === "." || value === "..") {
    throw new TypeError("An identifier must be a non-empty string");
  }

  return encodeURIComponent(value);
}

async function prepareBatch(operations) {
  checkSize(...operations.map(operation => operation.data?.content));
  return Promise.all(operations.map(async operation => {
    if (operation.action !== "create") {
      return operation;
    }

    return { ...withIdentifier(operation), data: await encodeContent(operation.data) };
  }));
}

function withIdentifier(fields) {
  return { ...fields, id: fields.id ?? createIdentifier() };
}

function createIdentifier() {
  if (crypto.randomUUID) {
    return crypto.randomUUID();
  }

  const bytes = crypto.getRandomValues(new Uint8Array(16));
  bytes[6] = (bytes[6] & 0x0f) | 0x40;
  bytes[8] = (bytes[8] & 0x3f) | 0x80;
  const hex = Array.from(bytes, byte => byte.toString(16).padStart(2, "0")).join("");
  return hex.replace(/^(.{8})(.{4})(.{4})(.{4})(.{12})$/, "$1-$2-$3-$4-$5");
}

async function encodeContent(fields) {
  if (!(fields?.content instanceof Blob)) {
    return fields;
  }

  checkSize(fields.content);
  const bytes = new Uint8Array(await fields.content.arrayBuffer());
  let binary = "";

  for (let start = 0; start < bytes.length; start += BASE64_CHUNK) {
    binary += String.fromCharCode(...bytes.subarray(start, start + BASE64_CHUNK));
  }

  return { ...fields, content: btoa(binary) };
}

function checkSize(...files) {
  const size = files.reduce((total, file) => total + (file instanceof Blob ? file.size : 0), 0);

  if (size > MAX_DOCUMENT_SIZE) {
    throw new PloudError("The files are larger than 20 MB", { code: "document_too_large" });
  }
}

function findStorage() {
  try {
    return (globalThis.location && globalThis.sessionStorage) ?? null;
  } catch {
    return null;
  }
}

function describeSession(session) {
  return session === null ? null : { access: session.access, expires: session.expires };
}

function parseObject(text) {
  try {
    const value = JSON.parse(text);
    return typeof value === "object" ? value : null;
  } catch {
    return null;
  }
}

function removeAnswer(url) {
  const answer = new URLSearchParams(url.hash.slice(1).replaceAll("+", "%2B"));

  if (!answer.get("state")?.startsWith(SIGN_IN_STATE)) {
    return null;
  }

  url.hash = "";
  return answer;
}

function signInError(code, { cause, ...details } = {}) {
  return Object.assign(new PloudError(`The sign-in did not succeed (${code})`, { code, cause }), details);
}

function isSameServer(server, baseUrl) {
  try {
    return new URL(server.includes("://") ? server : `https://${server}`).origin === new URL(baseUrl).origin;
  } catch {
    return false;
  }
}

function isDate(value) {
  return typeof value === "string" && /^\d{4}-\d{2}-\d{2}T/.test(value) && !Number.isNaN(Date.parse(value));
}

function createSecret() {
  return encodeBase64Url(crypto.getRandomValues(new Uint8Array(32)));
}

function encodeBase64Url(bytes) {
  return btoa(String.fromCharCode(...bytes)).replaceAll("+", "-").replaceAll("/", "_").replaceAll("=", "");
}

function checkToken(token) {
  if (token === undefined || token === null || token === "") {
    return null;
  }

  if (typeof token !== "string" || !/^[\x21-\x7e]+$/.test(token)) {
    throw new TypeError("The token is not valid");
  }

  return token;
}

function checkLanguage(language) {
  if (typeof language !== "string" || !/^[\w-]+$/.test(language)) {
    throw new TypeError("The language is not valid");
  }

  return language;
}

function findBaseUrl() {
  const url = new URL(import.meta.url);
  return url.protocol.startsWith("http") && url.pathname.endsWith(SCRIPT_PATH)
    ? `${url.origin}${url.pathname.slice(0, -SCRIPT_PATH.length)}`
    : undefined;
}

function parseBaseUrl(value) {
  if (!value) {
    throw new TypeError("baseUrl is required");
  }

  const url = new URL(value);
  const isLocal = /^(localhost|.+\.localhost|127\.0\.0\.1|\[::1\])$/.test(url.hostname);

  if (url.protocol !== "https:" && !(url.protocol === "http:" && isLocal)) {
    throw new TypeError("baseUrl must use https");
  }

  if (url.username || url.password || url.search || url.hash) {
    throw new TypeError("baseUrl must not contain credentials, a query or a fragment");
  }

  return `${url.origin}${url.pathname.replace(/\/+$/, "")}`;
}

function untilAborted(promise, signal) {
  if (!signal) {
    return promise;
  }

  return new Promise((resolve, reject) => {
    const abort = () => reject(signal.reason);

    if (signal.aborted) {
      abort();
    }

    signal.addEventListener("abort", abort, { once: true });
    promise.then(resolve, reject).finally(() => signal.removeEventListener("abort", abort));
  });
}

async function sleep(delay, signal) {
  let timer;

  try {
    await untilAborted(new Promise(resolve => {
      timer = setTimeout(resolve, delay);
    }), signal);
  } finally {
    clearTimeout(timer);
  }
}

function revoke(entry) {
  if (entry.url !== null) {
    URL.revokeObjectURL(entry.url);
    entry.url = null;
  }
}

function textOrNull(value) {
  return typeof value === "string" ? value : null;
}

function numberOrNull(value) {
  return typeof value === "number" ? value : null;
}
