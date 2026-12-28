# API v2

API v2 lets a web client, a script or an assistant read a cellar. It is **read-only** and returns JSON.

The examples use a made-up server and token:

```bash
PLOUD="https://ploud.example.com"
TOKEN="fake-token"
```

## Authentication

Send your PLOUD token in the `Authorization` header of every request, except for [translations](#translations). It is not accepted anywhere else, neither in the address nor in a cookie.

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
| `GET /v2/cellar` | Summary: number of objects of each type, latest wines and latest tastings |
| `GET /v2/cellar/{type}` | A page of objects |
| `GET /v2/cellar/{type}/{id}` | One object |
| `GET /v2/cellar/documents/{id}/content` | The file of a document |

Types are always plural and lowercase:

| Type | Content | Filters | `q` | Order |
|---|---|---|---|---|
| `wines` | Wines | `country`, `region`, `appellation`, `color`, `vintage`, `isFavorite`, `inStock` | Yes | Name |
| `racks` | Racks | | Yes | Name |
| `rack-items` | Rack slots | `rack`, `wine` | No | Rack identifier, row, column |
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

## Summary

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar"
```

```json
{
  "currency": "EUR",
  "timeLastModified": "2024-06-01T18:05:00Z",
  "size": 48234496,
  "counts": {
    "wines": 214,
    "bottles": 763,
    "tastingNotes": 58,
    "racks": 4,
    "rackItems": 240,
    "orders": 391,
    "documents": 187,
    "vendors": 12,
    "owners": 96,
    "countries": 50,
    "regions": 387,
    "appellations": 2605,
    "classifications": 24,
    "colors": 8,
    "grapes": 711,
    "bottleFormats": 17
  },
  "latestWines": [
    { "id": "w1", "name": "Château Exemple", "vintage": 2018, "timeCreated": "2024-05-01T12:30:00Z" }
  ],
  "latestTastingNotes": [
    {
      "id": "t1",
      "name": "First note",
      "vintage": 2018,
      "date": "2024-06-01T18:00:00Z",
      "note": 92,
      "wine": { "id": "w1", "name": "Château Exemple" }
    }
  ]
}
```

- `currency`: currency chosen in PLOC (3-letter ISO code). It also applies to `estimatePrice`. If none was chosen, the API returns `EUR`, while PLOC uses the currency of the device.
- `timeLastModified`: last change to the cellar on the server. If this date has not changed, there is no need to read everything again.
- `size`: size of the cellar file on the server, in bytes.
- `counts`: `wines` counts the wine records, `bottles` adds up their bottles.
- `latestWines`: the 5 wine records created most recently.
- `latestTastingNotes`: the 5 most recent tastings, by date. `vintage` is the vintage tasted.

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
| `isFavorite` | `true` or `false` |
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

Every object has `id`, `name`, `timeCreated` and `timeLastModified`.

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
  "grapes": "87% Cabernet sauvignon, 13% Merlot",
  "bottles": 6,
  "inventoryMode": "automatic",
  "isFavorite": true,
  "isPreSheet": false,
  "note": 95,
  "estimatePrice": 45,
  "degree": 13.5,
  "drinkPeriod": { "from": 2025, "to": 2040 },
  "apogee": null,
  "service": { "from": 16, "to": 18 },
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
    {
      "id": "ri1",
      "rack": { "id": "r1", "name": "Wall" },
      "row": 2,
      "column": 5,
      "caption": { "full": "3;F", "row": "3", "column": "F" },
      "tags": null,
      "qrCode": null
    }
  ],
  "orders": [
    {
      "id": "o1",
      "date": "2024-05-01T12:30:00Z",
      "purchases": 6,
      "consumptions": 0,
      "unitPrice": 14.5,
      "amount": 87,
      "currency": "EUR",
      "occasion": null,
      "vendor": { "id": "v1", "name": "Wine shop" },
      "comments": null
    }
  ],
  "tastingNotes": [
    {
      "id": "t1",
      "name": "First note",
      "date": "2024-06-01T18:00:00Z",
      "note": 92,
      "vintage": 2018,
      "mood": "happy",
      "color": { "r": 128, "g": 0, "b": 0, "hex": "#800000", "ocValue": "red" },
      "image": null
    }
  ],
  "documents": [
    { "id": "d1", "type": "image", "size": 48213, "width": 800, "height": 600, "timeCreated": "2024-05-01T12:30:00Z" }
  ],
  "timeCreated": "2024-05-01T12:30:00Z",
  "timeLastModified": "2024-06-01T18:00:00Z"
}
```

- `rackItems`, `orders`, `tastingNotes` and `documents` are always present when you read a single wine. In a list, ask for them with `include`:

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/wines?inStock=true&include=rackItems,orders,tastingNotes,documents"
```

- `note` goes from 1 to 100.
- `apogee` and `drinkPeriod` are years; `service` is the serving temperature in °C.
- `isPreSheet`: `true` until PLOC has finished creating the requested sheet. Its information may be incomplete.
- `inventoryMode`: `automatic` or `manual`.
- `grapes`: grape varieties separated by commas, with their percentage when known. PLOC only writes the name for a single grape at 100%.
- `meals`: `aperitif`, `soup`, `starter`, `charcuterie`, `seafood`, `fish`, `whiteMeat`, `game`, `poultry`, `redMeat`, `dishesAndVegetables`, `cheese`, `dessert`, `spicy`.
- `image` and `coverImage`: `id` is the identifier of a document.

### Rack and slot

- **Rack:** `model`, `rows`, `columns`, `gridLabel`, `gridDirection`, `gridCustomNaming`, `intervals`, `comments`.
- **Slot:** `rack`, `wine`, `row`, `column`, `caption`, `shape`, `display`, `contentAlignment`, `tags`, `qrCode`. `wine` is `null` if the slot is empty.

`row` and `column` start at **0**, unlike `page`. To show a position, use `caption` instead, the label shown in PLOC: `{ "full": "3;F", "row": "3", "column": "F" }`. It is `null` if the rack shows no labels. It is computed from the rack:

- `gridLabel`: `none`, `bothLetter`, `bothNumeric`, `xLetterYNumber` (letters for columns, numbers for rows) or `xNumberYLetter`.
- `gridDirection`: `default`, `reverseX`, `reverseY` or `reverseXY`. A reversed axis is counted from its end.
- `gridCustomNaming` shifts the first label: `{ "x": 2, "y": 0 }`, with `x` for columns and `y` for rows.
- `intervals`: gaps added in the rack, for example `{ "type": "row", "value": 2 }`. `type` is `row` or `column`, and `value` is the row or column concerned, starting at 0.

For a slot:

- `shape`: `round`, `square`, `hexagon`, `box` or `custom`.
- `display`: `default`, `small` or `large`.
- `contentAlignment`: `topLeft`, `topCenter`, `topRight`, `middleLeft`, `middleCenter`, `middleRight`, `bottomLeft`, `bottomCenter`, `bottomRight`.

### Order

`wine`, `vendor`, `date`, `purchases`, `consumptions`, `unitPrice`, `amount`, `currency`, `occasion`, `comments`, `productUrl`.

- `unitPrice`: `null` if the price is not set.
- `amount`: `unitPrice` multiplied by `purchases`, rounded to 2 decimals.
- `occasion`: `enjoy`, `party`, `gift`, `sale`, `beurk`, `vindredi`, `because`, `inventory`, `ephemeralCovid`.

### Tasting note

`wine`, `date`, `note`, `vintage`, `mood`, `color`, `comments`, `place`, `people`, `meals`, `template`, `sheet`, `source`, `sourceName`, `language`, `location`, `image`.

- `comments`, `place`, `people` and `meals`: comment, place, people present and dishes, as free text. Several values are separated by commas. PLOC treats `people` as a private field: avoid showing it publicly.
- `mood`: `nasty`, `blah`, `angry`, `banal`, `surprised`, `happy`, `love`.
- `source`: `me`, `professional`, `winery`, `plocr` (a PLOC user), `paid`.
- `color`: observed color, for example `{ "r": 128, "g": 0, "b": 0, "hex": "#800000", "ocValue": "red" }`. `r`, `g`, `b` and `hex` are `null` if no color was chosen.
- `ocValue`: color family of the wine, `red`, `white`, `rose`, `champagne`, `misc` or `sweet`. `red` can also mean that the family was not recorded.
- `template`: sheet template, `simple`, `expert` or `whisky`.
- `sheet`: detailed tasting sheet, or `null` if nothing is filled in.

```json
{
  "decanting": 2,
  "serviceTemperature": 17,
  "whiskyType": null,
  "visual": { "intensity": "deep", "limpidity": "clear", "brightness": "bright", "fluidity": "flowing" },
  "nose": {
    "impression": "complex",
    "intensity": "aromatic",
    "aromas": [{ "name": "cherry", "hex": "#c9193a" }]
  },
  "mouth": {
    "attack": null,
    "sugar": "dry",
    "alcohol": "generous",
    "acidity": "fresh",
    "tannins": "firm",
    "saltiness": null,
    "persistence": "long",
    "caudalies": 8
  }
}
```

`decanting` is in hours, `serviceTemperature` in °C and `caudalies` in seconds. `visual`, `nose` and `mouth` are `null` if that part is empty. `aromas` holds free text, in the user's language.

| Field | Values |
|---|---|
| `visual.intensity` | `pale`, `medium`, `deep` |
| `visual.limpidity` | `clear`, `veiled`, `hazy`, `cloudy` |
| `visual.brightness` | `dull`, `matt`, `bright`, `brilliant`, `crystalClear` |
| `visual.fluidity` | `viscous`, `oily`, `thick`, `flowing`, `fluid` |
| `nose.impression` | `defect`, `dubious`, `simple`, `clean`, `complex` |
| `nose.intensity` | `closed`, `discreet`, `aromatic`, `intense` |
| `mouth.attack` | `weak`, `broad`, `clean`, `powerful` |
| `mouth.sugar` | `dry`, `offDry`, `soft`, `mediumSweet`, `sweet` |
| `mouth.alcohol` | `low`, `generous`, `rich`, `hot` |
| `mouth.acidity` | `flat`, `soft`, `fresh`, `crisp` |
| `mouth.tannins` | `light`, `rough`, `firm`, `powerful` |
| `mouth.saltiness` | `absent`, `iodized`, `marine`, `seaweed` |
| `mouth.persistence` | `short`, `medium`, `long`, `lasting` |

Android stores these values in the language of the phone. The API converts them. A text it does not recognize is returned as it is.

### Document

`parent`, `type`, `contentType`, `size` in bytes, `width`, `height`, `order`, `keywords`, `tags`.

- `parent`: `{ "type": "wine", "id": "w1", "name": "Château Exemple" }`. Here, `type` is singular: `wine`, `rack`, `rack-item`, `tasting-note`, `order`, `document`, `country`, `region`, `appellation`, `classification`, `color`, `grape`, `bottle-format`, `owner`, `vendor`.
- `type`: `word`, `excel`, `pdf`, `powerPoint`, `image`, `rtf`, `movie`, `html`, `text`, `sound`, `zip`, `folder`.

The content is never part of a list or of a single object. To get it:

```bash
curl -H "Authorization: Bearer $TOKEN" -o label.jpg "$PLOUD/v2/cellar/documents/d1/content"
```

JPEG, PNG, WebP, GIF and HEIC images keep their type. Any other file, including SVG and HTML, is returned as an attachment with the `application/octet-stream` type.

### Owner and vendor

- **List:** `country`, `website`.
- **Single object:** also `contact`, `email`, `phone`, `mobilePhone`, `fax`, `address1`, `address2`, `postalCode`, `city`, `location`, `comments`.

### Other types

| Type | Extra fields |
|---|---|
| `regions` | `country` |
| `appellations` | `region`, and `country` taken from the region |
| `colors` | `hex`, for example `#c9193a`, and `ocValue`, the color family |
| `bottle-formats` | `volume` in liters |
| `countries`, `classifications`, `grapes` | None |

## Translations

Cellar responses contain stable names, such as `beurk` or `redMeat`, whatever the language. This route gives the texts to display. It does not need a token.

```bash
curl "$PLOUD/v2/translations?language=en"
```

```json
{
  "language": "en",
  "translations": {
    "order.occasion.beurk": "Yuck",
    "wine.meals.redMeat": "red meats",
    "tastingNotes.visual.limpidity.clear": "Clear",
    "tslimpidity": "Limpidity"
  }
}
```

- `language`: `fr`, `en`, `es`, `de`, `it` or `pt`. Without this parameter, the language comes from the `Accept-Language` header, then English is used.

| Key | Text |
|---|---|
| `order.occasion.{value}` | Values of `occasion` in an order |
| `wine.meals.{value}` | Values of `meals` in a wine |
| `tastingNotes.{field}.{value}` | Values of the tasting sheet, for example `tastingNotes.mouth.sugar.dry` |
| Other keys | PLOC keys, unchanged, for example `tslimpidity` for the "Limpidity" title |

The texts are built into the published versions of PLOUD. If you build PLOUD yourself, they are missing and the route answers `translations_not_found`.

## Errors

```json
{ "status": "error", "error": "invalid_parameter", "parameter": "pageSize" }
```

- `error` is only present when the server can tell the cause.
- `parameter` is only present for 400 errors. It gives the name of the parameter at fault.

| Code | `error` | Cause |
|---|---|---|
| 400 | `unknown_parameter` | Unknown parameter, or not accepted by this type |
| 400 | `invalid_parameter` | Value refused, or parameter given twice |
| 401 | | Token missing, expired or refused |
| 403 | | Not allowed by this token |
| 404 | `unknown_type` | Unknown type |
| 404 | `object_not_found` | Object not found |
| 404 | `content_not_found` | Document without content |
| 404 | `cellar_not_found` | No cellar on this server for this account |
| 404 | `translations_not_found` | Texts missing from this version of PLOUD |
| 404 | | Unknown address, or API v2 [disabled](configuration.md#settings) on this server: `/version` then returns `"api": false` under `features` |
| 405 | | Method not accepted |
| 503 | `cellar_unavailable` | Cellar locked or unreadable: try again later. If the error persists, check the server logs. |
| 503 | | Authorization temporarily impossible: try again later |

Parameter names are case-sensitive: `pageSize`, not `pagesize`.

## Privacy

Responses must not be cached (`Cache-Control: no-store`). With the default settings, PLOUD does not write the searched text to its logs. Your web server or proxy, however, may record the full address of each request, including `q`: IIS often does. Turn off query string logging if you want to avoid this.
