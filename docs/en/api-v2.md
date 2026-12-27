# API v2

API v2 lets a web client, a script or an assistant read a cellar. It is **read-only** and returns JSON.

The examples use a made-up server and token:

```bash
PLOUD="https://ploud.example.com"
TOKEN="fake-token"
```

## Authentication

Send your PLOUD token in the `Authorization` header of every request. It is not accepted anywhere else, neither in the address nor in a cookie.

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar"
```

- A token gives access to one cellar only: the one of its account.
- Both `read` and `write` tokens can read.

| Route | Purpose |
|---|---|
| `GET /v2/token` | What the token allows (`access`) and when it expires (`expires`) |
| `POST /v2/token/renew` | Extends the token |
| `POST /v2/token/revoke` | Revokes the token |

## Cellar routes

| Route | Response |
|---|---|
| `GET /v2/cellar` | Summary: `wines`, `racks`, `tastingNotes`, and `fileSize` in bytes |
| `GET /v2/cellar/{type}` | A page of objects |
| `GET /v2/cellar/{type}/{id}` | One object |
| `GET /v2/cellar/documents/{id}/content` | The file of a document |

Types are always plural:

| Type | Content | Filters | `q` | Order |
|---|---|---|---|---|
| `wines` | Wines | `country`, `region`, `appellation`, `color`, `vintage`, `favorite`, `inStock` | Yes | Name |
| `racks` | Racks | | Yes | Name |
| `rack-items` | Rack slots | `rack`, `wine` | No | Rack, row, column |
| `tasting-notes` | Tasting notes | `wine` | Yes | Date, most recent first |
| `orders` | Bottles added and removed | `wine` | No | Date, most recent first |
| `documents` | Photos and files | `parent` | Yes | Name |
| `countries` | Countries | | Yes | Name |
| `regions` | Regions | `country` | Yes | Name |
| `appellations` | Appellations | `region`, `country` | Yes | Name |
| `classifications` | Classifications | | Yes | Name |
| `colors` | Wine colors | | Yes | Name |
| `grapes` | Grape varieties | | Yes | Name |
| `bottle-formats` | Bottle formats | | Yes | Name |
| `owners` | Estates and owners | | Yes | Name |
| `vendors` | Vendors | | Yes | Name |

## Pages

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/regions?page=3&pageSize=50"
```

```json
{
  "items": [],
  "page": 3,
  "pageSize": 50,
  "totalItems": 387,
  "totalPages": 8
}
```

- `page` starts at **1**. Default: 1.
- `pageSize` goes from 1 to 200. Default: 50.
- To read everything, keep going until `totalPages`.
- A page past the last one returns an empty list.
- If `totalItems` changes between two pages, the cellar was modified: start again from page 1.

## Filters

Filters can be combined with each other and with `q`. All of them must match.

| Filter | Value |
|---|---|
| `country`, `region`, `appellation`, `color`, `rack`, `wine`, `parent` | Identifier of the object |
| `vintage` | Year, from 1 to 9999 |
| `favorite` | `true` or `false` |
| `inStock` | `true`: at least one bottle; `false`: none |

For example, the red wines in stock from one region:

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/wines?region=2686&color=8024&inStock=true"
```

Always use the identifier, not the name. To find it, search for the object with `q`. An unknown identifier returns an empty list.

## Search

`q` searches the name, and also the cuvée for wines.

```bash
curl -G -H "Authorization: Bearer $TOKEN" --data-urlencode "q=chateau margaux" "$PLOUD/v2/cellar/wines"
```

- Accents and case are ignored.
- Every word must be present, in any order.
- The text must be 2 to 100 characters long.

## Response format

- **Missing value:** `null`. A note, vintage, price, degree or temperature of 0 in the app counts as not set.
- **Dates:** ISO 8601 in UTC, for example `2024-05-01T12:30:00Z`.
- **Reference:** `{ "id": "2584", "name": "France" }`. `name` is `null` if the object was deleted.
- **Predefined text:** a value the server does not know is `null`.

Every object has `id`, `name`, `createdAt` and `updatedAt`.

### Wine

```json
{
  "id": "w1",
  "name": "Château Exemple",
  "cuvee": null,
  "vintage": 2018,
  "country": { "id": "2584", "name": "France" },
  "region": { "id": "2686", "name": "Bordeaux" },
  "appellation": { "id": "2719", "name": "Margaux" },
  "classification": null,
  "color": { "id": "8024", "name": "Red" },
  "bottleFormat": { "id": "7585", "name": "Bottle" },
  "owner": null,
  "grapes": [
    { "name": "Cabernet sauvignon", "percentage": 87 },
    { "name": "Merlot", "percentage": 13 }
  ],
  "bottles": 6,
  "inventoryMode": "automatic",
  "favorite": true,
  "note": 95,
  "estimatedPrice": 45,
  "degree": 13.5,
  "drinkPeriod": { "from": 2025, "to": 2040 },
  "apogeePeriod": null,
  "servingTemperature": { "from": 16, "to": 18 },
  "meals": ["redMeat", "cheese"],
  "comments": null,
  "tags": null,
  "reference": null,
  "productUrl": null,
  "language": "en",
  "location": null,
  "image": { "id": "d1", "width": 800, "height": 600 },
  "coverImage": null,
  "rackItems": [
    { "id": "ri1", "rack": { "id": "r1", "name": "Wall" }, "row": 2, "column": 5 }
  ],
  "orders": [
    {
      "id": "o1",
      "date": "2024-05-01T12:30:00Z",
      "purchased": 6,
      "consumed": 0,
      "unitPrice": 14.5,
      "currency": "EUR",
      "occasion": null,
      "vendor": { "id": "v1", "name": "Wine shop" }
    }
  ],
  "tastingNotes": [
    { "id": "t1", "name": "First note", "date": "2024-06-01T18:00:00Z", "note": 92 }
  ],
  "createdAt": "2024-05-01T12:30:00Z",
  "updatedAt": "2024-06-01T18:00:00Z"
}
```

- `rackItems`, `orders` and `tastingNotes` are always present when you read a single wine. In a list, ask for them with `include`:

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/wines?inStock=true&include=rackItems,orders,tastingNotes"
```

- `note` goes from 1 to 100.
- `inventoryMode`: `automatic` or `manual`.
- `grapes`: a single grape with no percentage counts as 100. When there are several, a percentage that is not given is `null`.
- `meals`: `aperitif`, `soup`, `starter`, `charcuterie`, `seafood`, `fish`, `whiteMeat`, `game`, `poultry`, `redMeat`, `dishesAndVegetables`, `cheese`, `dessert`.
- `image` and `coverImage`: `id` is the identifier of a document.

### Rack and slot

- **Rack:** `model`, `rows`, `columns`, `legend`, `naming`, `rowLabelOffset`, `columnLabelOffset`, `intervals`, `comments`.
- **Slot:** `rack`, `wine`, `row`, `column`, `shape`, `display`, `alignment`, `tags`, `qrCode`. `wine` is `null` if the slot is empty.

`row` and `column` start at **0**, unlike `page`. The label shown in PLOC depends on the rack:

- `legend`: `none`, `letters`, `numbers`, `columnLettersRowNumbers` or `columnNumbersRowLetters`.
- `naming`: `default`, `reverseColumns`, `reverseRows` or `reverseBoth`. A reversed axis is counted from its end.
- `rowLabelOffset` and `columnLabelOffset` shift the first label.

### Order

`wine`, `vendor`, `date`, `purchased`, `consumed`, `unitPrice`, `currency`, `occasion`, `comments`, `productUrl`.

`occasion`: `enjoy`, `party`, `gift`, `sale`, `lost`, `vinDredi`, `because`, `inventory`, `lockdown`.

### Tasting note

`wine`, `date`, `note`, `vintage`, `mood`, `color`, `source`, `sourceName`, `language`, `location`, `image`.

- `mood`: `nasty`, `blah`, `angry`, `banal`, `surprised`, `happy`, `superStar`.
- `source`: `me`, `professional`, `winery`, `plocr`, `paid`.
- `color`: the color observed, for example `#800000`.

### Document

`parent`, `type`, `contentType`, `size` in bytes, `width`, `height`, `order`, `keywords`, `tags`.

- `parent`: `{ "type": "wine", "id": "w1", "name": "Château Exemple" }`. Here, `type` is singular.
- `type`: `word`, `excel`, `pdf`, `powerPoint`, `image`, `rtf`, `movie`, `html`, `text`, `sound`, `zip`, `folder`.

The content is never part of a list or of a single object. To get it:

```bash
curl -H "Authorization: Bearer $TOKEN" -o label.jpg "$PLOUD/v2/cellar/documents/d1/content"
```

JPEG, PNG, WebP, GIF and HEIC images keep their type. Any other file, including SVG and HTML, is returned as an attachment with the `application/octet-stream` type.

### Owner and vendor

- **List:** `country`, `website`.
- **Single object:** also `contactName`, `email`, `phone`, `mobile`, `fax`, `address1`, `address2`, `postalCode`, `city`, `location`, `comments`.

### Other types

| Type | Extra fields |
|---|---|
| `regions` | `country` |
| `appellations` | `region`, and `country` taken from the region |
| `colors` | `hex`, for example `#c9193a` |
| `bottle-formats` | `volume` in liters |
| `countries`, `classifications`, `grapes` | None |

## Errors

```json
{ "status": "error", "error": "invalid_page_size" }
```

`error` is only present when the server can tell the cause.

| Code | `error` | Cause |
|---|---|---|
| 400 | `unknown_parameter` | Unknown parameter, or not accepted by this type |
| 400 | `invalid_page`, `invalid_page_size`, `invalid_q`, `invalid_include`, `invalid_vintage`, `invalid_in_stock`… | Value refused, or parameter given twice. The code repeats the parameter name. |
| 401 | | Token missing, expired or refused |
| 403 | | Not allowed by this token |
| 404 | `unknown_type` | Unknown type |
| 404 | `object_not_found` | Object not found |
| 404 | `content_not_found` | Document without content |
| 404 | `cellar_not_found` | No cellar on this server for this account |
| 405 | | Method not accepted |
| 503 | `cellar_unavailable` | Cellar locked or unreadable: try again later |
| 503 | | Authorization temporarily impossible: try again later |

Parameter names are case-sensitive: `pageSize`, not `pagesize`.

## Privacy

Responses must not be cached (`Cache-Control: no-store`). With the default settings, PLOUD does not write the searched text to its logs. Your web server or proxy, however, may record the full address of each request, including `q`: IIS often does. Turn off query string logging if you want to avoid this.
