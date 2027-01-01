# JavaScript SDK

🌐 **English** | [Français](../fr/sdk-js.md)

Use the JavaScript SDK to build your own web front end for your cellar. It covers the whole [API v2](api-v2.md), with no interface, no framework and no dependency. PLOUD serves it itself, in the same version as the server.

It works in recent browsers and with Node 20 or later.

## Getting started

```js
import { createPloudClient } from "https://ploud.example.com/v2/sdk/ploud.js";

const ploud = createPloudClient();
let session = null;

try {
  session = await ploud.auth.complete();
} catch (error) {
  console.error(error);
}

if (session === null) {
  button.onclick = () => ploud.auth.signIn({ access: "write" });
} else {
  const summary = await ploud.cellar.summary({ timeZone: "Europe/Paris" });
  const wines = await ploud.wines.all({ inStock: true, phase: ["ready", "apogee"] });
}
```

If your front end is tied to a single server, import the SDK from that server, as above. If it connects to each user's own server, copy [ploud.js](../../sdk/js/src/ploud.js) into your project and set `baseUrl`: importing code from an address that someone typed would give that code access to your page.

For TypeScript, also copy [ploud.d.ts](../../sdk/js/src/ploud.d.ts) and [schema.d.ts](../../sdk/js/src/schema.d.ts) next to `ploud.js`.

| Option | Purpose | Default |
|---|---|---|
| `baseUrl` | Address of the server, in `https`, except for `localhost` | The server that provided the SDK |
| `token` | The token, or a function that returns it, read before each request. Only use it if you handle [sign-in](#sign-in) yourself | The one from the sign-in |
| `onUnauthorized` | Function called when the token is refused. It returns a new token, or `null` | None |
| `language` | Language of the texts | The one of the browser |
| `retry` | Number of retries | 2 |
| `timeout` | Time limit of a request, in milliseconds. Document uploads and downloads, batches and `optimize` get at least 2 minutes. `Infinity` disables this limit | 30,000 |
| `storage` | Where to keep the session: an object with `getItem`, `setItem` and `removeItem` | `sessionStorage` |
| `fetch` | Replaces `fetch`, for example in your tests | `fetch` |

Every method that sends a request accepts `{ signal, timeout, language }` as its last argument. `signal` lets you cancel with an `AbortController`. `objectUrl` does not accept `language`.

## Sign-in

`signIn` sends the person to the PLOC sign-in page, then they come back to your page. Your front end never sees their password.

1. Call `ploud.auth.complete()` each time the page loads. On the way back from PLOC, this method finishes the sign-in. Otherwise, it finds the session of the tab again. It returns `{ access, expires }`, or `null` if nobody is signed in.
2. Call `ploud.auth.signIn()` when the person clicks your button.

Use a single client per page. If your front end has a router, call `complete()` before starting it: the answer from PLOC arrives after the `#` of the address.

| Option of `signIn` | Purpose | Default |
|---|---|---|
| `access` | Access requested, `read` or `write` | `read` |
| `returnUrl` | Page to come back to, on the same site | The current page |

- Your page must be in `https`, with a domain name. PLOC refuses `localhost`: during development, use the [`token`](#token) option.
- The person sees the domain name of your site and the access requested, then accepts or refuses. PLOC asks again at each sign-in.
- If your site has a content security policy (CSP), allow `https://api.PLOC.co` in `connect-src`, in addition to the PLOUD server.
- The session stays in `sessionStorage`: it disappears with the tab. It also ends if the token is refused, expired or revoked.
- To sign out, call `ploud.token.revoke()`.
- `complete` fails with one of these `code` values: `access_denied` if the person refused, `sign_in_unavailable` if PLOC is unavailable, `wrong_server` if the account belongs to another PLOUD server, `sign_in_mismatch` if the request does not come from this tab, `code_refused` if the code has expired, or `sign_in_failed`. Then offer to start again, except for `wrong_server`: `error.server` gives the address of the server of the account.

## Methods

| Space | Methods |
|---|---|
| `wines`, `rackItems`, `tastingNotes`, `orders`, `countries`, `regions`, `appellations`, `classifications`, `colors`, `grapes`, `bottleFormats`, `owners`, `vendors` | `list`, `all`, `pages`, `get`, `create`, `update`, `delete` |
| `racks` | The same, and `duplicate` |
| `documents` | `list`, `all`, `pages`, `get`, `create`, `upload`, `content`, `objectUrl`, `delete` |
| `cellar` | `summary`, `batch`, `optimize` |
| `stats` | `wines`, `orders`, `racks`, `tastingNotes` |
| `issues` | `list`, `all`, `pages` |
| `tastingNoteTemplates` | `list`, `get`, `create`, `delete` |
| `translations` | `get`, `languages` |
| `auth` | `signIn`, `complete` |
| `token` | `get`, `renew`, `revoke` |
| `server` | `version`, `sdkVersion` |

`ploud.close()` frees the images and refuses any further call.

Fields and filters have the same names as in [API v2](api-v2.md).

## Reading

```js
import { NONE } from "https://ploud.example.com/v2/sdk/ploud.js";

const page = await ploud.wines.list({ vintage: [2018, 2019], region: NONE, page: 2 });
const wine = await ploud.wines.get("w1");
const byColor = await ploud.stats.wines({ groupBy: ["color"], sort: "bottles", limit: 5 });

for await (const { items } of ploud.orders.pages({ direction: "out" })) {
  console.log(items.length);
}
```

- `list` returns one page, `all` every object, `pages` the pages one by one.
- `NONE` finds the objects whose field is not filled in.
- If the number of objects changes while reading, `all` starts again, three times at most, and `pages` fails with `list_changed`. A change that keeps the same number is not detected.
- `all` does not return the `translations` of the pages. Use `ploud.translations.get()`.

## Writing

```js
const { object: created } = await ploud.wines.create({ name: "Château Exemple", vintage: 2018, appellation: "2719" });
await ploud.wines.update(created, { note: 92 });

const order = await ploud.orders.get("o1");
await ploud.cellar.batch([
  { action: "update", type: "order", id: order.id, timestamp: order.timestamp, data: { occasion: "party" } },
  { action: "create", type: "order", data: { wine: created.id, consumptions: 1, occasion: "enjoy" } }
]);
```

- `update` and `delete` take the object you read, because they need its `id` and `timestamp`.
- The answer contains `saved` and `deleted`, as in the API. `object` is the object concerned, or `null` if it was deleted or if nothing changed.
- A write sometimes changes other objects, for example the wine of an order. Update your display from `saved` and `deleted`.
- The SDK chooses the `id` of new objects, so you can retry without creating a duplicate.

## Images and files

```js
const { object: label } = await ploud.documents.upload({
  name: "Label",
  parent: { type: "wine", id: "w1" },
  usage: "image",
  file: input.files[0]
});

const image = await ploud.documents.objectUrl(label.id);
img.src = image.url;
```

- An `img` tag cannot send your token: `objectUrl` downloads the document and gives it a local address. Call `image.release()` once it is no longer displayed.
- `content` returns the file in `blob`, without an address.
- The files of one request cannot exceed 20 MB in total.
- Only display a document in an `img` tag. An HTML or SVG file opened in your page could read your token.

## Errors

```js
import { PloudApiError } from "https://ploud.example.com/v2/sdk/ploud.js";

try {
  await ploud.wines.update(wine, { note: 92 });
} catch (error) {
  if (error instanceof PloudApiError && error.code === "object_changed") {
    console.log(await ploud.wines.get(wine.id));
  } else {
    throw error;
  }
}
```

| Class | Cause | Useful properties |
|---|---|---|
| `PloudApiError` | The server refused the request | `status`, `code`, `parameter`, `operation`, `count` |
| `PloudNetworkError` | No readable answer | `outcome`, `objectId` |
| `PloudTimeoutError` | Time limit exceeded. It is also a `PloudNetworkError` | `outcome`, `objectId` |
| `PloudError` | Class shared by the other three, and errors of the SDK itself | `code`: `list_changed`, `client_closed`, `document_too_large` or a [sign-in](#sign-in) code |

- `code` is one of the [API errors](api-v2.md#errors). It is `null` if the server gives no cause.
- `outcome` is `unknown` for a write without an answer: it may have been saved. Check with `get` and `objectId`. For a batch, `objectId` is `null`: choose the `id` of the creations yourself if you want to be able to check.
- The SDK retries reads after a network error or a 503. It retries a write only if PLOUD itself answered 503, and never `racks.duplicate` or `cellar.optimize`.

## Token

If you get the token by other means than `ploud.auth`, give it to the SDK:

```js
const client = createPloudClient({
  token: () => sessionStorage.getItem("ploud-token"),
  onUnauthorized: async () => {
    const token = await signIn();
    sessionStorage.setItem("ploud-token", token);
    return token;
  }
});
```

- The SDK does not store the token you give it. It never renews a token on its own: use `ploud.token.get()` to read its expiry date and `ploud.token.renew()` to extend it.
- If several requests are refused at once, `onUnauthorized` is called only once. Do not call this same client inside that function.
- `ploud.token.revoke()` revokes the token and closes the client, even if the token was already refused.
- A malicious script in your page can read the token. Avoid `localStorage`, and ask for a `read` token if your front end does not write.

## Versions

`ploud.server.sdkVersion()` gives the version of the SDK provided by the server. `ploud.server.version()` gives that of the server and tells whether API v2 is active. A server older than your copy of the SDK may answer 404 or `unknown_parameter` to a new feature.
