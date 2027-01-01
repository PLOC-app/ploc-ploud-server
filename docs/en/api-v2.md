# API v2

🌐 **English** | [Français](../fr/api-v2.md)

API v2 lets a web client, a script or an assistant read and change a cellar. It returns JSON.

The examples use a made-up server and token:

```bash
PLOUD="https://ploud.example.com"
TOKEN="fake-token"
```

For a web front end, the [JavaScript SDK](sdk-js.md) covers the whole API.

## Postman

The [openapi-v2.yaml](../openapi-v2.yaml) file describes every route in the OpenAPI format. Postman, Bruno and Insomnia can import it.

In Postman:

1. Choose **Import**, then the file, then **Postman Collection**.
2. In the import settings, choose **Example** for the parameters and **Tags** for the folders, and turn off optional parameters. Otherwise, Postman sends every filter at once.
3. In the variables of the collection, set `baseUrl` to the address of your server and `bearerToken` to your token.

Identifiers such as `w1` are examples: replace them with those of your cellar. Write requests change your real cellar.

## Authentication

Send your PLOUD token in the `Authorization` header of every request, except for [translations](#translations) and the [SDK](sdk-js.md). It is not accepted anywhere else, neither in the address nor in a cookie.

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar"
```

- A token gives access to one cellar only: the one of its account.
- Both `read` and `write` tokens can read. You need a `write` token to [write](#writing-to-the-cellar).

| Route | Purpose |
|---|---|
| `GET /v2/token` | What the token allows (`access`) and when it expires (`expires`) |
| `POST /v2/token/renew` | Extends the token |
| `POST /v2/token/revoke` | Revokes the token |

### Sign someone in

A web front end gets a token from PLOC, without going through your server. The [SDK](sdk-js.md#sign-in) does this for you. Without it:

1. Create two random values, `state` (256 characters at most) and `verifier` (43 to 128 characters), and keep them in the tab. Compute `challenge`, the SHA-256 of `verifier` in base64url without `=`.
2. Open `https://api.PLOC.co/v1/sdk/auth?redirect_uri=…&state=…&access=read&challenge=…` in the browser. `access` is `read` or `write`. `redirect_uri` is your page, in `https` with a domain name.
3. The person comes back to `redirect_uri` with `#code=…&state=…`, or `#error=access_denied&state=…` if they refused. Check that `state` is yours.
4. Send `{ "Code": "…", "Verifier": "…", "Redirect_Uri": "…" }` with `POST` to `https://api.PLOC.co/v1/sdk/token`, with the same `redirect_uri`. The answer contains `ploud_token`, `access`, `expires` and `server`. A 400 error means that the code is refused, and 503 that PLOC is unavailable.
5. Check that `server` is the address of your server before sending it the token: the account may belong to another PLOUD server.

### From a browser

A page on any site can call API v2 and `/version` (CORS). The token is still required. Only the `Authorization`, `Content-Type` and `x-ploc-language` headers are accepted, and `Content-Disposition` can be read in the response.

| Route | Purpose |
|---|---|
| `GET /v2/sdk/ploud.js` | The [JavaScript SDK](sdk-js.md), without a token |
| `GET /v2/sdk/version` | Its version, for example `{ "version": "2.0.0" }`, without a token |

## Cellar routes

| Route | Response |
|---|---|
| `GET /v2/cellar` | Summary: number of objects of each type, latest wines, latest bottles in and out, latest tastings |
| `GET /v2/cellar/{type}` | A page of objects |
| `GET /v2/cellar/{type}/{id}` | One object |
| `GET /v2/cellar/stats/wines` | [Statistics](#statistics) about wines and bottles |
| `GET /v2/cellar/stats/orders` | [Statistics](#movements) about purchases and consumptions |
| `GET /v2/cellar/stats/racks` | [Statistics](#racks) about how full the racks are |
| `GET /v2/cellar/stats/tasting-notes` | [Statistics](#tastings) about tasting notes |
| `GET /v2/cellar/tasting-note-templates` | Tasting [sheet templates](#sheet-templates) |
| `GET /v2/cellar/issues` | [Issues](#issues) found in the cellar |
| `GET /v2/cellar/documents/{id}/content` | The file of a document |

In the address, types are always plural and lowercase:

| Type | Content | Filters | `q` | Order |
|---|---|---|---|---|
| `wines` | Wines | `wine`, `country`, `region`, `appellation`, `classification`, `color`, `vintage`, `bottleFormat`, `owner`, `isFavorite`, `phase`, `grape`, `meal`, `tag`, `inStock` | Yes | Name |
| `racks` | Racks | | Yes | Name |
| `rack-items` | Rack slots | Those of [racks](#racks) | No | Rack identifier, row, column |
| `tasting-notes` | Tasting notes | Those of [tastings](#tastings) | Yes | Date, most recent first |
| `orders` | Bottles added and removed | Those of [movements](#movements) | No | Date, most recent first |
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
  "stats": {
    "timeZone": "UTC",
    "wines": {
      "count": 168,
      "bottles": 763,
      "unracked": 567,
      "estimateValue": 19700,
      "estimatedBottles": 610,
      "phases": { "tooYoung": 210, "ready": 254, "apogee": 164, "past": 38, "none": 97 }
    },
    "racks": { "occupied": 196, "capacity": 240, "free": 44 },
    "purchases": {
      "month": { "from": "2024-06-01", "to": "2024-06-15", "orders": 0, "bottles": 0, "spent": [] },
      "lastMonth": {
        "from": "2024-05-01",
        "to": "2024-05-31",
        "orders": 2,
        "bottles": 12,
        "spent": [{ "currency": "EUR", "amount": 240, "bottles": 12, "averageUnitPrice": 20 }]
      },
      "year": {
        "from": "2024-01-01",
        "to": "2024-06-15",
        "orders": 9,
        "bottles": 54,
        "spent": [{ "currency": "EUR", "amount": 960, "bottles": 48, "averageUnitPrice": 20 }]
      },
      "last12Months": {
        "from": "2023-06-16",
        "to": "2024-06-15",
        "orders": 26,
        "bottles": 132,
        "spent": [{ "currency": "EUR", "amount": 2480, "bottles": 120, "averageUnitPrice": 20.67 }]
      }
    },
    "consumptions": {
      "month": {
        "from": "2024-06-01",
        "to": "2024-06-15",
        "orders": 3,
        "bottles": 4,
        "occasions": [{ "occasion": "enjoy", "bottles": 3 }, { "occasion": null, "bottles": 1 }]
      },
      "lastMonth": {
        "from": "2024-05-01",
        "to": "2024-05-31",
        "orders": 6,
        "bottles": 9,
        "occasions": [{ "occasion": "enjoy", "bottles": 5 }, { "occasion": "party", "bottles": 4 }]
      },
      "year": {
        "from": "2024-01-01",
        "to": "2024-06-15",
        "orders": 31,
        "bottles": 43,
        "occasions": [{ "occasion": "enjoy", "bottles": 27 }, { "occasion": "gift", "bottles": 6 }, { "occasion": null, "bottles": 10 }]
      },
      "last12Months": {
        "from": "2023-06-16",
        "to": "2024-06-15",
        "orders": 74,
        "bottles": 105,
        "occasions": [{ "occasion": "enjoy", "bottles": 71 }, { "occasion": "gift", "bottles": 12 }, { "occasion": null, "bottles": 22 }]
      }
    },
    "tastingNotes": {
      "month": { "from": "2024-06-01", "to": "2024-06-15", "count": 1, "rated": 1, "averageNote": 92 },
      "lastMonth": { "from": "2024-05-01", "to": "2024-05-31", "count": 3, "rated": 2, "averageNote": 85 },
      "year": { "from": "2024-01-01", "to": "2024-06-15", "count": 14, "rated": 12, "averageNote": 87.25 },
      "last12Months": { "from": "2023-06-16", "to": "2024-06-15", "count": 36, "rated": 31, "averageNote": 86.42 }
    }
  },
  "latest": {
    "wines": [
      {
        "id": "w1",
        "name": "Château Exemple",
        "vintage": 2018,
        "color": { "id": "8024", "name": "Red", "hex": "#c9193a", "ocValue": "red" },
        "country": { "id": "2584", "name": "France" },
        "region": { "id": "2686", "name": "Bordeaux" },
        "appellation": { "id": "2719", "name": "Margaux" },
        "classification": null,
        "bottleFormat": { "id": "7585", "name": "Bottle" },
        "grapes": "87% Cabernet sauvignon, 13% Merlot",
        "bottles": 6,
        "timeCreated": "2024-05-01T12:30:00Z"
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
        "comments": null,
        "wine": {
          "id": "w1",
          "name": "Château Exemple",
          "vintage": 2018,
          "color": { "id": "8024", "name": "Red", "hex": "#c9193a", "ocValue": "red" }
        }
      }
    ],
    "tastingNotes": [
      {
        "id": "t1",
        "name": "First note",
        "vintage": 2018,
        "date": "2024-06-01T18:00:00Z",
        "note": 92,
        "mood": "happy",
        "color": { "r": 128, "g": 0, "b": 0, "hex": "#800000", "ocValue": "red" },
        "fields": {
          "introduction": {
            "tsplace": "Chez Paul",
            "tspeople": "Anne, Marc",
            "tsmeals": "Lamb, Gratin",
            "tscomments": "Very elegant"
          }
        },
        "wine": {
          "id": "w1",
          "name": "Château Exemple",
          "vintage": 2018,
          "color": { "id": "8024", "name": "Red", "hex": "#c9193a", "ocValue": "red" }
        }
      }
    ]
  }
}
```

- `currency`: currency chosen in PLOC (3-letter ISO code). It also applies to `estimatePrice`. If none was chosen, the API returns `EUR`, while PLOC uses the currency of the device.
- `timeLastModified`: last change to the cellar on the server. If this date has not changed, there is no need to read everything again.
- `size`: size of the cellar file on the server, in bytes.
- `counts`: `wines` counts the wine records, `bottles` adds up their bottles.
- `stats`: the main figures of the cellar. For details, use the [statistics](#statistics) routes.
  - `wines`: only wines with at least one bottle. `count` counts these wines, and `phases` their bottles by [drinking phase](#drinking-phase). `none`: unknown phase.
  - `racks`: occupied slots, capacity and empty slots of the [racks](#racks).
  - `purchases`: bottles in. `bottles` counts all of them, including inventory corrections, and `spent` only those with a price, by currency.
  - `consumptions`: consumptions. `orders` counts the movements and `bottles` the bottles taken out, including sales (`sale`), losses (`beurk`) and inventory corrections (`inventory`): `occasions` splits them by [occasion](#order). A movement with both purchases and consumptions also counts in `purchases`.
  - `tastingNotes`: tasting notes from all sources. `averageNote` is the average of the `rated` notes with a score, or `null`.
  - `month` and `year`: the current month and year, up to today. `lastMonth`: the whole previous month. `last12Months`: the last 12 months. `from` and `to` are included, and can be passed to `/v2/cellar/stats/orders` and `/v2/cellar/stats/tasting-notes`.
  - Days follow `UTC`. For another time zone, add for example `?timeZone=Europe/Paris`. Only `timeZone` and [`language`](#language) are accepted.
- `latest`: the 5 latest objects of each type, most recent first. To read everything, use the cellar routes.
  - `wines`: the wine records created most recently.
  - `orders`: the most recent bottles in and out, by date.
  - `tastingNotes`: the most recent tastings, by date. `vintage` is the vintage tasted and `color` the color observed. `fields` is described in [Tasting note](#tasting-note). `tspeople` is a private field: avoid showing it publicly. The texts of the keys are in [`translations`](#sheet-texts), at the root of the response.
  - The `wine` of an order or a tasting also gives the vintage and color of the wine record. If the wine was deleted, only `id` is filled in.
  - In `latest`, the color of a wine also contains `hex` and `ocValue`, the color family (`red`, `white`, `rose`, `champagne`, `misc` or `sweet`).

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
| `country`, `region`, `appellation`, `classification`, `color`, `bottleFormat`, `owner`, `rack`, `wine`, `parent` | Identifier of the object |
| `vintage` | Year, from 1 to 9999 |
| `isFavorite` | `true` or `false` |
| `phase` | [Drinking phase](#drinking-phase): `tooYoung`, `ready`, `apogee` or `past` |
| `grape`, `tag` | Name of the grape or tag, ignoring accents and case |
| `meal` | A value of [`meals`](#wine), for example `redMeat` |
| `inStock` | `true`: at least one bottle; `false`: none |

For example, the red wines in stock from one region:

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/wines?region=2686&color=8024&inStock=true"
```

For the list and the statistics of wines, slots, tastings and movements:

- A filter accepts several values separated by commas, except `inStock`, `direction`, `place` and `aroma`: `phase=ready,apogee` returns the wines that are in either phase.
- `none` returns the wines where the field is not filled in, for example `region=none`. It does not apply to `wine`, `isFavorite` and `inStock`. A tag or a name written exactly `none` can therefore not be used as a filter.
- `phaseYear` computes `phase` for a year other than the current one. It is only accepted for wines and slots.
- `timeZone` gives the time zone of the dates and of the current year, for example `Europe/Paris`. Default: `UTC`.

The [statistics](#statistics) routes accept the same filters: to show what a group counts, pass its `id` or its value to the list. For example, the bottles taken out in May 2026:

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/orders?direction=out&from=2026-05-01&to=2026-05-31&timeZone=Europe/Paris"
```

For objects, always use the identifier, not the name. To find it, search for the object with `q`. An unknown identifier returns an empty list.

## Search

`q` searches the name, and also the cuvée for wines.

```bash
curl -G -H "Authorization: Bearer $TOKEN" --data-urlencode "q=chateau margaux" "$PLOUD/v2/cellar/wines"
```

- Accents and case are ignored.
- Every word must be present, in any order.
- The text must be 2 to 100 characters long.

## Statistics

`GET /v2/cellar/stats/wines` counts wines and bottles, and can split them into groups.

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/stats/wines?groupBy=color&inStock=true&limit=1"
```

```json
{
  "groupBy": ["color"],
  "overlapping": false,
  "timeZone": "UTC",
  "phaseYear": 2026,
  "currency": "EUR",
  "total": { "wines": 168, "bottles": 763, "unracked": 567, "estimateValue": 19700, "estimatedBottles": 610 },
  "groupCount": 4,
  "groups": [
    {
      "color": { "id": "8024", "name": "Red", "hex": "#c9193a", "ocValue": "red" },
      "wines": 104,
      "bottles": 512,
      "unracked": 380,
      "estimateValue": 14200,
      "estimatedBottles": 430
    }
  ]
}
```

| Measure | Content |
|---|---|
| `wines` | Wine records, including those without bottles: add `inStock=true` to leave them out |
| `bottles` | Bottles in the cellar |
| `unracked` | Bottles that are not stored in any rack |
| `estimateValue` | `estimatePrice` multiplied by the bottles, in the `currency` currency. `null` if no price is filled in |
| `estimatedBottles` | Bottles counted in `estimateValue` |

| Parameter | Effect |
|---|---|
| `groupBy` | One or two axes separated by a comma, with only one of `grape`, `meal` and `tag`. Without it, only `total` is filled in |
| `sort` | Orders the groups by a measure, from largest to smallest |
| `limit` | Maximum number of groups. `groupCount` gives the total number |
| `inStock`, `timeZone`, `phaseYear` | Same as the wine [filters](#filters) |

Axes: `wine`, `country`, `region`, `appellation`, `classification`, `color`, `vintage`, `bottleFormat`, `owner`, `isFavorite`, `phase`, `grape`, `meal` and `tag`. Every axis is also a filter, with the same values as for the list of wines. To show the wines of a group, pass its `id` or value to `/v2/cellar/wines`.

- An axis set to `null` groups the wines where it is not filled in. If the object was deleted, only `id` is filled in.
- The groups add up to `total`, unless `overlapping` is `true`. Empty groups are not returned.
- `overlapping` is `true` with `grape`, `meal` and `tag`: a wine with several grapes counts in each of them, but only once in `total`.
- If an axis is also used as a filter, only the requested groups are returned: `groupBy=tag&tag=keep` only gives `keep`.
- `grape` and `tag` are read from the `grapes` and `tags` texts of the wine, separated by commas. Grape percentages are ignored. If a name is written in several ways, the group uses the most frequent one.
- Without `sort`, vintages are in ascending order, phases go from `tooYoung` to `past` and the other axes are ordered by number of bottles. `null` always comes last.
- `page`, `pageSize`, `q` and `include` are not accepted.

### Drinking phase

`phase` compares the periods of the wine with the current year, or with `phaseYear`. The limits come from `drinkPeriod` or, failing that, from `apogee`.

| Phase | Year |
|---|---|
| `apogee` | Within the `apogee` period, if its start and end are filled in |
| `tooYoung` | Before the period |
| `past` | After the period |
| `ready` | Within the period, outside the apogee |
| `null` | No period, or inconsistent periods |

The bottles that will be at their peak in 2028, by region:

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/stats/wines?groupBy=region&phase=apogee&phaseYear=2028&inStock=true"
```

The food pairings of the wines to drink now:

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/stats/wines?groupBy=meal&phase=ready,apogee&inStock=true"
```

### Movements

`GET /v2/cellar/stats/orders` counts purchases, consumptions and spending. `groupBy`, `sort` and `limit` work as for wines, and the filters are those of the `/v2/cellar/orders` list.

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/stats/orders?groupBy=month&direction=in&from=2026-01-01&to=2026-12-31&timeZone=Europe/Paris"
```

```json
{
  "groupBy": ["month"],
  "overlapping": false,
  "timeZone": "Europe/Paris",
  "total": {
    "orders": 14,
    "purchases": 66,
    "consumptions": 0,
    "spent": [{ "currency": "EUR", "amount": 1215.5, "bottles": 60, "averageUnitPrice": 20.26 }],
    "lastDate": "2026-05-12T10:00:00Z"
  },
  "groupCount": 5,
  "groups": [
    {
      "month": "2026-01",
      "orders": 3,
      "purchases": 18,
      "consumptions": 0,
      "spent": [{ "currency": "EUR", "amount": 342, "bottles": 18, "averageUnitPrice": 19 }],
      "lastDate": "2026-01-24T09:30:00Z"
    }
  ]
}
```

| Measure | Content |
|---|---|
| `orders` | Recorded movements |
| `purchases` | Bottles in |
| `consumptions` | Bottles out |
| `spent` | Amount of the purchases, one line per currency. `bottles` and `averageUnitPrice` only include purchases with a price |
| `lastDate` | Date of the last movement |

| Parameter | Effect |
|---|---|
| `from`, `to` | First and last day included, in the `2026-01-31` format. If `from` is after `to`, `to` is refused |
| `direction` | `in` only counts purchases, `out` only consumptions |
| `timeZone` | Time zone of the days, months and years. `UTC` by default |

Axes: those of wines, plus `year`, `month` (`2026-01`), `occasion` and `vendor`. Every axis is also a filter.

- Amounts in different currencies are never added together. `currency` is `null` if the currency is not filled in.
- `spent` cannot be used with `sort`.
- Movements without a date are grouped under `null`. With `from` or `to`, they are not counted.
- `phase` is computed for the year of the movement: it tells whether the wine was ready when it was drunk. `phaseYear` is not accepted.
- The wine axes come from the current record. If it was deleted, they are `null`, except `wine`.
- Without `sort`, years and months are in ascending order, and the other axes are ordered by number of bottles in and out.

Consumptions by occasion:

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/stats/orders?groupBy=occasion&direction=out"
```

### Racks

`GET /v2/cellar/stats/racks` counts the slots of the racks. `groupBy`, `sort` and `limit` work as for wines, and the filters are those of the `/v2/cellar/rack-items` list.

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/stats/racks?groupBy=rack&sort=free&limit=1"
```

```json
{
  "groupBy": ["rack"],
  "overlapping": false,
  "timeZone": "UTC",
  "phaseYear": 2026,
  "total": { "wines": 92, "occupied": 196, "capacity": 240, "free": 44 },
  "groupCount": 4,
  "groups": [
    { "rack": { "id": "r1", "name": "Wall" }, "wines": 31, "occupied": 52, "capacity": 72, "free": 20 }
  ]
}
```

| Measure | Content |
|---|---|
| `wines` | Different wines. A wine stored in two racks counts in each of them, but only once in `total` |
| `occupied` | Slots that contain a wine |
| `capacity` | Rows multiplied by columns |
| `free` | Empty slots |

Axes: those of wines, plus `rack` and `rackItemTag`, the tags of the slots. Every axis is also a filter. `timeZone` and `phaseYear` are accepted, as for wines.

- `rackItemTag` reads the `tags` of the slot, and `tag` those of the wine. `rackItemTag` is one of the axes with several values: it sets `overlapping` to `true` and cannot be crossed with `grape`, `meal` or `tag`.
- With `rackItemTag`, `capacity` and `free` only count the slots with that tag.
- An empty slot has no wine. As soon as a wine axis is used, as an axis or as a filter, only occupied slots are counted, and `capacity` and `free` are `null`.
- Without `sort`, the groups are ordered by `occupied`. `sort=capacity` and `sort=free` are refused with a wine axis.
- A slot whose wine was deleted counts in `occupied`.
- A slot counts as one bottle.
- `occupied` plus `free` can exceed `capacity` if some slots are outside the rack, for example after reducing its size.

The tags of the wines stored in a rack:

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/stats/racks?groupBy=tag&rack=r1"
```

The slot tags of two racks:

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/stats/racks?groupBy=rack,rackItemTag&rack=r1,r2"
```

### Tastings

`GET /v2/cellar/stats/tasting-notes` counts tasting notes and computes their average. `groupBy`, `sort` and `limit` work as for wines, `from`, `to` and `timeZone` as for [movements](#movements). The filters are those of the `/v2/cellar/tasting-notes` list.

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/stats/tasting-notes?groupBy=region&source=me&sort=averageNote&limit=1"
```

```json
{
  "groupBy": ["region"],
  "overlapping": false,
  "timeZone": "UTC",
  "total": { "tastingNotes": 58, "rated": 51, "averageNote": 86.27, "minNote": 62, "maxNote": 97, "lastDate": "2026-05-12T19:00:00Z" },
  "groupCount": 9,
  "groups": [
    {
      "region": { "id": "2686", "name": "Bordeaux" },
      "tastingNotes": 14,
      "rated": 12,
      "averageNote": 90.5,
      "minNote": 81,
      "maxNote": 97,
      "lastDate": "2026-04-02T19:30:00Z"
    }
  ]
}
```

| Measure | Content |
|---|---|
| `tastingNotes` | Tasting notes |
| `rated` | Those with a score |
| `averageNote`, `minNote`, `maxNote` | Average, lowest and highest score. `null` if none has a score |
| `lastDate` | Date of the last tasting |

Axes: those of wines, plus `year`, `month`, `mood`, `source`, `template` and:

| Axis | Content |
|---|---|
| `tastingNoteVintage` | Vintage tasted. `vintage` is the one of the wine record |
| `place` | Place. As it can contain a comma, its filter only accepts one value |
| `person` | People present |
| `tastingNoteMeal` | Dishes, read from `tsmeals`. `meal` is the pairing suggested on the wine record |
| `aroma` | Aromas of the tasting sheet. Its filter only accepts one value |

Every axis is also a filter.

- `person`, `tastingNoteMeal` and `aroma` have several values: they set `overlapping` to `true` and cannot be crossed with each other, nor with `grape`, `meal` or `tag`.
- `place`, `person`, `tastingNoteMeal` and `aroma` are free text. Accents and case are ignored.
- `phase` is computed for the year of the tasting. `phaseYear` is not accepted.
- Notes without a date are grouped under `null`. With `from` or `to`, they are not counted.
- `template` is `null` for custom templates.
- Without `sort`, years, months and `tastingNoteVintage` are in ascending order, and the other axes are ordered by number of notes.
- `averageNote` mixes all sources. For your own notes, add `source=me`.

> `person` gives names of people, which PLOC treats as private: avoid showing them publicly. A filter such as `person=Anne` or `place=Chez Paul` is part of the address, which can be recorded in the logs of your server or proxy.

Who you taste with most often:

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/stats/tasting-notes?groupBy=person&source=me"
```

## Issues

`GET /v2/cellar/issues` checks the consistency of the cellar and returns a [page](#pages) of issues. Nothing is changed or repaired.

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/issues?severity=error,warning&pageSize=2"
```

```json
{
  "items": [
    {
      "code": "missing-image",
      "severity": "error",
      "object": { "type": "wine", "id": "w1", "name": "Château Exemple", "vintage": 2018, "color": { "id": "8024", "name": "Red" } },
      "details": { "field": "coverImage", "document": "d1" }
    },
    {
      "code": "stock-mismatch",
      "severity": "warning",
      "object": { "type": "wine", "id": "w1", "name": "Château Exemple", "vintage": 2018, "color": { "id": "8024", "name": "Red" } },
      "details": { "actual": 6, "expected": 5, "purchases": 6, "consumptions": 1, "racked": 2 }
    }
  ],
  "page": 1,
  "pageSize": 2,
  "totalItems": 2,
  "totalPages": 1
}
```

`severity` is `error` (lost or unusable data), `warning` (questionable data) or `info`. Issues are sorted in that order, then by code.

| `code` | `severity` | Issue | `details` |
|---|---|---|---|
| `invalid-stock` | `error` | Stock is negative, or lower than the number of racked bottles | `bottles`, `racked` |
| `stock-mismatch` | `warning` | Stock differs from what the purchases, consumptions and racks add up to | `actual`, `expected`, `purchases`, `consumptions`, `racked` |
| `unsupported-inventory-mode` | `info` | Wine whose `inventoryMode` is not `automatic` | `inventoryMode` |
| `broken-reference` | `error` | Link to an object that does not exist, for example a document whose wine, tasting note or order was deleted | `field`, `id` |
| `missing-parent` | `warning` | Order without a wine, rack item without a rack, or document without a parent, except folders and images used by a wine or a tasting note | `field` |
| `empty-order` | `info` | Order without any bottle purchased or consumed | |
| `missing-name` | `warning` | Wine without a name | |
| `missing-region` | `warning` | Appellation without a region, or wine with an appellation but no region | `field`, and `expected` for a wine |
| `missing-country` | `warning` | Region without a country, or wine with a region but no country | `field`, and `expected` for a wine |
| `place-mismatch` | `warning` | Wine whose region is not the appellation's, or whose country is not the region's | `field`, `actual`, `expected` |
| `missing-image` | `error` | `image` or `coverImage` of a wine, or `image` of a tasting note: the document does not exist | `field`, `document` |
| `empty-image` | `error` | Same field: the document has no content | `field`, `document` |
| `invalid-image` | `warning` | Same field: the document is not an image | `field`, `document` |
| `empty-document` | `warning` | Document without content, except folders | |
| `duplicate-position` | `warning` | Several bottles in the same place of a rack, except in `box` rack items | `row`, `column`, `ids` |
| `outside-rack` | `warning` | Rack item outside the limits of its rack | `row`, `column`, `rows`, `columns` |
| `unreadable-object` | `error` | Object with an unreadable field. It can prevent its whole list from being read (`cellar_unavailable`) | `fields` |
| `deleted-object` | `error` | Object that is present but marked as deleted: sync ignores changes from a device that has not received the deletion yet | |
| `ambiguous-identifier` | `warning` | Identifiers of the same type that differ only by case | `ids` |
| `invalid-value` | `warning` | Value out of range, such as a rating above 100, a negative price or an invalid currency | `field`, `value` |
| `reversed-period` | `warning` | `drinkPeriod`, `apogee` or `service` that starts after it ends | `field`, `from`, `to` |
| `future-timestamp` | `warning` | `timestamp` more than one day ahead | `timestamp` |
| `unused` | `info` | Region or appellation without any wine, or vendor without any order. The catalog supplied by PLOC is not reported | |

- `code`, `type` and `severity` filter the issues and accept several comma-separated values. `type` is singular, as in `object`: `type=wine,rackItem`.
- `type` also accepts `globalParameter`, a cellar setting such as the currency. When unreadable, it blocks the summary and the wine statistics.
- For a wine, `object` also contains `vintage` and `color`. These two properties are omitted when not set, and for the other types. The name of `color` is `null` if the color no longer exists.
- One object can have several issues.
- `fields` gives the internal field names, which can differ from those of the API.
- For `stock-mismatch`, `expected` is the stock PLOUD calculates from the orders and racks. The next purchase or consumption created through the API will start from this value, not from `actual`. If it is too low, a purchase is probably missing: add it first.
- For `missing-region` and `missing-country`, `expected` is the region of the appellation or the country of the region. It is `null` if unknown.
- A stock without any purchase or consumption is not a `stock-mismatch`: PLOUD keeps it.
- `details` is `null` when there is nothing to add.

## Response format

- **Missing value:** `null`. A note, vintage, price, degree or temperature of 0 in the app counts as not set.
- **Dates:** ISO 8601 in UTC, for example `2024-05-01T12:30:00Z`.
- **Reference:** `{ "id": "2584", "name": "France" }`. `name` is `null` if the object was deleted.
- **Predefined text:** a value the server does not know is `null`.

Every object has `id`, `name`, `timeCreated`, `timeLastModified` and `timestamp`. `timestamp` is the version of the object: it changes with every modification and is used to [write](#update).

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
      "comments": null,
      "timestamp": 1714566600000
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
  "timeLastModified": "2024-06-01T18:00:00Z",
  "timestamp": 1717264800000
}
```

- `rackItems`, `orders`, `tastingNotes` and `documents` are always present when you read a single wine. In a list, ask for them with `include`:

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/wines?inStock=true&include=rackItems,orders,tastingNotes,documents"
```

- Each item of `tastingNotes` contains its `fields`, described in [Tasting note](#tasting-note). The texts of the keys are in [`translations`](#sheet-texts).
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

`wine`, `date`, `note`, `vintage`, `mood`, `color`, `template`, `fields`, `source`, `sourceName`, `language`, `location`, `image`.

- `mood`: `nasty`, `blah`, `angry`, `banal`, `surprised`, `happy`, `love`.
- `source`: `me`, `professional`, `winery`, `plocr` (a PLOC user), `paid`.
- `color`: observed color, for example `{ "r": 128, "g": 0, "b": 0, "hex": "#800000", "ocValue": "red" }`. `r`, `g`, `b` and `hex` are `null` if no color was chosen.
- `ocValue`: color family of the wine, `red`, `white`, `rose`, `champagne`, `misc` or `sweet`. `red` can also mean that the family was not recorded.
- `template`: sheet template, `simple`, `expert`, `whisky` or the name of an [added template](#sheet-templates). `null` if PLOUD does not recognize it.
- `fields`: content of the sheet, grouped by section, or `null` if the note has no sheet yet.

```json
{
  "introduction": { "tsplace": "Chez Paul", "tspeople": "Anne, Marc", "tscarafage": 2, "INAO glass": "Yes" },
  "tsvisual": { "tsintensity": "tsintensity3", "tslimpidity": null },
  "tsnose": { "tsaromas": [{ "name": "cherry", "hex": "#c9193a" }] },
  "tsending": { "tscomments": "Very elegant" }
}
```

- A section, a field or a choice is identified by its PLOC key, or by its name if it has no key, like `INAO glass`. A section with neither a key nor a name is called `introduction`.
- The PLOC sections are `tsvisual` (visual), `tsnose` (nose), `tsstuffy` (mouth), `tsending` (conclusion) and `tsintroduction`.
- Every field of the sheet is present: `null` means that the field is not filled in. The date and the color are not included: they are in `date` and `color`.
- A custom field can be a text or a list of choices. If two fields of a section have the same name, only the first one is returned. Other custom types are not returned, but the API keeps them.
- Several people or dishes are separated by commas. PLOC treats `tspeople` as a private field: avoid showing it publicly.
- `translations` gives the text of the keys in the response: see [Sheet texts](#sheet-texts).

| Key | Field | Value |
|---|---|---|
| `tsplace` | Place | Text |
| `tspeople` | People present | Text |
| `tsmeals` | Dishes | Text |
| `tscomments` | Comment | Text |
| `tswhiskytype` | Type of whisky | Text |
| `tscarafage` | Decanting | Hours, whole number from 1 to 48 |
| `tsservice` | Serving temperature | °C, above 0 and up to 100 |
| `tscaudalie` | Caudalies | Seconds, whole number from 1 to 36 |
| `tsaromas`, `tswhiskyaromas` | Aromas | List of `{ "name", "hex" }`, at most 100. `name` is required |
| `tsintensity` | Visual intensity | `tsintensity1` pale, `tsintensity2` medium, `tsintensity3` deep |
| `tslimpidity` | Limpidity | `tslimpidity1` clear, `tslimpidity2` veiled, `tslimpidity3` hazy, `tslimpidity4` cloudy |
| `tsshine` | Brightness | `tsshine1` dull, `tsshine2` matt, `tsshine3` bright, `tsshine4` brilliant, `tsshine5` crystal clear |
| `tsfluidity` | Fluidity | `tsfluidity1` viscous, `tsfluidity2` oily, `tsfluidity3` thick, `tsfluidity4` flowing, `tsfluidity5` fluid |
| `tsfeeling` | Nose impression | `tsfeeling1` defect, `tsfeeling2` dubious, `tsfeeling3` simple, `tsfeeling4` clean, `tsfeeling5` complex |
| `tsintensityv` | Nose intensity | `tsintensityv1` closed, `tsintensityv2` discreet, `tsintensityv3` aromatic, `tsintensityv4` intense |
| `tsattaque` | Attack | `tsattaque1` weak, `tsattaque2` broad, `tsattaque3` clean, `tsattaque4` powerful |
| `tssugar` | Sugar | `tssugar1` dry, `tssugar1b` off-dry, `tssugar3` medium sweet, `tssugar4` sweet, `tssugar2` soft (old notes) |
| `tsalcohol` | Alcohol | `tsalcohol1` low, `tsalcohol2` generous, `tsalcohol3` rich, `tsalcohol4` hot |
| `tsacidity` | Acidity | `tsacidity1` flat, `tsacidity2` soft, `tsacidity3` fresh, `tsacidity4` crisp |
| `tstannin` | Tannins | `tstannin1` light, `tstannin2` rough, `tstannin3` firm, `tstannin4` powerful |
| `tssalty` | Saltiness | `tssalty1` absent, `tssalty2` iodized, `tssalty3` sea smell, `tssalty4` seaweed smell |
| `tspersistence` | Persistence | `tspersistence1` short, `tspersistence2` medium, `tspersistence3` long, `tspersistence4` lasting |

PLOC may offer lower limits, for example 25 °C for `tsservice`, or 24 for `tscarafage` and `tscaudalie` on Android. A higher value is displayed, but may be lowered to that limit if the user changes it.

Android may have stored these choices in the language of the phone. The API converts them to keys. A text it does not recognize is returned as it is.

### Document

`parent`, `type`, `contentType`, `size` in bytes, `width`, `height`, `order`, `keywords`, `tags`.

- `parent`: `{ "type": "wine", "id": "w1", "name": "Château Exemple" }`. Here, `type` is singular: `wine`, `rack`, `rackItem`, `tastingNote`, `order`, `document`, `country`, `region`, `appellation`, `classification`, `color`, `grape`, `bottleFormat`, `owner`, `vendor`.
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

## Writing to the cellar

You need a `write` token. Every type can be changed. A [document](#adding-a-document) can be created and deleted, but not edited.

| Route | Purpose |
|---|---|
| `POST /v2/cellar/{type}` | Creates an object |
| `PATCH /v2/cellar/{type}/{id}` | Changes the fields you send |
| `DELETE /v2/cellar/{type}/{id}` | Deletes an object |
| `POST /v2/cellar/racks/{id}/duplicate` | Duplicates a rack, without its wines |
| `POST /v2/cellar/tasting-note-templates` | Adds a tasting [sheet template](#sheet-templates) |
| `DELETE /v2/cellar/tasting-note-templates/{name}` | Deletes a sheet template |
| `POST /v2/cellar/batch` | Applies several operations, all or none |
| `POST /v2/cellar/optimize` | [Shrinks the file](#optimize-the-file) of the cellar |

The body is JSON, with the `Content-Type: application/json` header (or `multipart/form-data` to [add a document](#adding-a-document)), and at most 1 MB, or 29 MB for `POST /v2/cellar/documents` and `batch`. `DELETE` and `optimize` have no body.

### Create

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{ "name": "Château Exemple", "vintage": 2018, "appellation": "2719" }' \
  "$PLOUD/v2/cellar/wines"
```

- `id` is optional: it is a UUID, created by the server if you do not send one. Send it if you want to be able to retry safely: a second creation with the same `id` answers `identifier_used`.
- The identifier of a deleted object cannot be used again.

### Update

```bash
curl -X PATCH -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{ "timestamp": 1717264800000, "note": 92, "comments": null }' \
  "$PLOUD/v2/cellar/wines/w1"
```

- `timestamp` is required: send back the one you read. If the object has changed since, the API answers `object_changed` and changes nothing. Read the object again before retrying.
- A field you do not send keeps its value. `null` clears it, except for `name`, `isFavorite`, `date`, `rows`, `columns`, `hex`, the `wine` of an order, the `country` of a region and the `region` of an appellation. For `gridLabel`, `gridDirection`, `display`, `contentAlignment` and `ocValue`, `null` restores the default value. This also applies to `from` and `to` in `drinkPeriod`, `apogee` and `service`. `location` always needs both `latitude` and `longitude`.

### Delete

```bash
curl -X DELETE -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/orders/o1?timestamp=1714566600000"
```

Deleting a wine is permanent. It also deletes its orders, its tasting notes and its documents. Its slots stay in the racks, but empty.

Deleting a tasting note also deletes its documents.

Deleting an owner or a vendor also deletes its documents. Its wines or orders are kept, but their `owner` or `vendor` becomes `null`: they are in the response too.

For the other types, wines are always kept:

| Deletion | Effect |
|---|---|
| Country | Also deletes its regions and their appellations. Clears `country`, `region` and `appellation` from its wines, and `country` from owners and vendors |
| Region | Also deletes its appellations. Clears `region` and `appellation` from wines, which keep their country |
| Appellation, color, classification, bottle format | Clears the link from wines |
| Grape | Does not change wines: their `grapes` field is a text |

The documents of deleted objects are deleted with them. Deleting a country from the catalog supplied by PLOC can delete hundreds of appellations: they are all in `deleted`, and their identifiers cannot be reused.

Deleting a document also removes it from the wines and tasting notes that use it: their `image` or `coverImage` becomes `null`, and they are in the response. If the tasting note has other images left, the first one becomes its `image`. A wine follows the same rule, but only if it has neither an `image` nor a `coverImage` left. This also applies when the document is deleted with its wine or another object. Deleting a folder also deletes the documents it contains.

### Response

The response holds every object changed or deleted, including the wine whose stock changed. `data` has the same format as when reading; it is shortened here. A creation answers with code 201. If your values are already those of the object, nothing is saved: `saved` is empty and the `timestamp` does not change.

```json
{
  "saved": [
    { "type": "order", "data": { "id": "0b0e7c1e-6f55-4a53-9d0f-2f4f6a6f2c11", "consumptions": 1, "timestamp": 1717351200000 } },
    { "type": "wine", "data": { "id": "w1", "bottles": 5, "timestamp": 1717351200000 } }
  ],
  "deleted": []
}
```

### Fields

Fields have the same names as when reading. A link to another object is written with its identifier alone: `"country": "2584"`.

| Type | Fields you can write |
|---|---|
| `wines` | `name` (required), `cuvee`, `vintage`, `country`, `region`, `appellation`, `classification`, `color`, `bottleFormat`, `owner`, `grapes`, `inventoryMode`, `isFavorite`, `note`, `estimatePrice`, `degree`, `drinkPeriod`, `apogee`, `service`, `meals`, `comments`, `tags`, `reference`, `language`, `location` |
| `orders` | `wine` (required, cannot be changed afterwards), `purchases`, `consumptions`, `date`, `unitPrice`, `currency`, `occasion`, `vendor`, `comments` |
| `racks` | `name`, `rows`, `columns` (required), `model`, `comments`, `gridLabel`, `gridDirection`, `gridCustomNaming`, `intervals`, `populateRackItems`, `rackItems` (on creation only): see [Creating a rack](#creating-a-rack) |
| `rack-items` | `rack`, `row`, `column` (required, on creation only), `shape` (on creation only), `display`, `contentAlignment`, `tags`, `qrCode`, `wine`; `moveTo` and `order` on update: see [Placing and drinking bottles](#placing-and-drinking-bottles) |
| `tasting-notes` | `name`, `wine`, `date`, `note`, `vintage`, `mood`, `color`, `template` (on creation only), `fields`, `source`, `sourceName`, `language`, `location`: see [Creating a tasting note](#creating-a-tasting-note) |
| `owners`, `vendors` | `name` (required), `country`, `website`, `contact`, `email`, `phone`, `mobilePhone`, `fax`, `address1`, `address2`, `postalCode`, `city`, `location`, `comments` |
| `countries`, `classifications`, `grapes` | `name` (required) |
| `regions` | `name`, `country` (required) |
| `appellations` | `name`, `region` (required) |
| `colors` | `name`, `hex` (required), `ocValue` |
| `bottle-formats` | `name` (required), `volume` in liters, from 0 to 1,000 |
| `documents` | On creation only: `name`, `parent` (required), `content` or `url`, `contentType`, `usage`, `keywords`, `tags`: see [Adding a document](#adding-a-document) |

- **Text:** at most 255 characters; 10,000 for `comments`, `tags`, `keywords` and `grapes`, and for the texts of `fields` in a tasting note; 10 for `language`.
- **Contact details:** the format of `email`, `phone` and `website` is not checked. Check `website` before you make it a link.
- **Origin:** an appellation sets its region, and a region sets its country. If you only change the country, a region and an appellation from another country are cleared. Contradictory values are refused.
- **Moving a region or an appellation:** if you change the country of a region, its wines change country too. If you change the region of an appellation, its wines change region and country. They are in the response.
- **Color:** `hex` is `#` followed by 6 hexadecimal digits. `ocValue` is `misc` by default.
- **Grape:** renaming a grape does not change the `grapes` field of wines.
- **Stock:** `bottles` cannot be written. To add or remove bottles, create an order with `purchases` or `consumptions`. The server works out the stock again: purchases minus consumptions, but never less than the number of bottles placed in racks.
- **Date:** with a time zone, for example `2024-06-01T10:00:00+02:00`. Without `date`, an order or a tasting note is dated when it is created.
- **Currency:** 3-letter ISO code, in capitals.

### Creating a rack

A rack is created with its slots, in one of two ways:

- `"populateRackItems": true`: the server creates an empty slot for each position.
- `rackItems`: you send the list of slots.

You must choose one of the two, otherwise the API answers `invalid_parameter`.

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{ "name": "Wall", "rows": 6, "columns": 8, "populateRackItems": true }' \
  "$PLOUD/v2/cellar/racks"
```

With your own slots:

```json
{
  "name": "Shelf",
  "rows": 2,
  "columns": 2,
  "rackItems": [
    { "row": 0, "column": 0, "wine": "w1" },
    { "row": 0, "column": 1 }
  ]
}
```

- `rows` and `columns` go from 1 to 50. A larger existing rack keeps its size, but a dimension above 50 can no longer be increased.
- Each slot needs `row` and `column`, starting at 0. It also accepts `id`, `shape`, `display`, `contentAlignment`, `tags`, `qrCode` and `wine`. Two slots cannot have the same position.
- For now, `shape` only accepts `round`. Other shapes are refused on creation.
- `rackItems` does not have to cover every position, and the missing slots can be added later.
- `wine` places a bottle without creating an order. The stock of the wine only goes up if it is lower than the number of bottles placed in racks.
- Default values: `gridLabel` is `bothNumeric`, `gridDirection` is `default`, `shape` is `round`, `display` is `default` and `contentAlignment` is `middleCenter`.
- `x` and `y` in `gridCustomNaming` go from 0 to 200.
- `intervals` accepts several gaps of the same type, but only one per row or column. `value` must be within the grid.
- The response holds the rack and all its slots, with their identifiers.

### Changing or deleting a rack

`PATCH /v2/cellar/racks/{id}` changes the fields you send. `rackItems` is not accepted here: each slot is changed with its own route.

- **Enlarge:** increase `rows` or `columns`. With `"populateRackItems": true`, the server creates an empty slot for each position without one. Otherwise, the new positions have no slot.
- **Reduce:** slots outside the new grid are deleted, and so are their `intervals` if you do not send any. Rows and columns are removed from the end.
- **Delete:** `DELETE /v2/cellar/racks/{id}` also deletes all the slots of the rack.

Documents linked to a deleted rack or slot are deleted with it.

To add a single slot, use `POST /v2/cellar/rack-items` with `rack`, `row` and `column`. `DELETE /v2/cellar/rack-items/{id}` deletes one.

A slot that holds a bottle is never deleted: the API answers `slot_occupied` and changes nothing, even if only one slot of the rack is occupied. Move, take out or drink the bottles first. In a [batch](#batches), you can empty the slots, then delete or reduce the rack.

### Duplicating a rack

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/racks/r1/duplicate"
```

The request has no body: if you send one, it is ignored. The copy keeps the grid, the labels, the `intervals`, `model`, `comments` and the look of the slots. Wines, `tags` and `qrCode` are not copied.

The copy is named after the rack, followed by a number starting at 2: `Wall` gives `Wall #2`, then `Wall #3`. Duplicating `Wall #2` also gives the next number, not `Wall #2 #2`. A name that is too long is shortened to at most 255 characters.

The response has code 201 and holds the new rack and its slots. Each call creates a copy: if in doubt after a network error, read the list of racks before retrying. Duplication is not available in a batch.

### Placing and drinking bottles

Slots are changed with `PATCH /v2/cellar/rack-items/{id}`. A position missing from `rack-items` cannot hold a bottle: create its slot first.

| Action | Fields |
|---|---|
| Place a bottle | `"wine": "w1"` |
| Place a bottle and create the purchase | `"wine": "w1", "order": { "purchases": 6, "unitPrice": 14.5 }` |
| Move the bottle to another slot | `"moveTo": "ri2"` |
| Take the bottle out without drinking it | `"wine": null` |
| Drink the bottle and create the consumption | `"wine": null, "order": { "occasion": "enjoy" }` |

For example, to drink a bottle:

```bash
curl -X PATCH -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{ "timestamp": 1717264800000, "wine": null, "order": { "occasion": "enjoy" } }' \
  "$PLOUD/v2/cellar/rack-items/ri1"
```

- `order` is optional. It accepts the fields of an order, except `wine`, which is the one of the slot. `purchases` (placing) or `consumptions` (taking out) is 1 by default: `"order": {}` is enough.
- `order` requires placing or taking out a bottle in the same request. If `wine` is missing or does not change, the API answers `invalid_parameter`.
- With `order`, the stock of the wine is worked out again. Without `order`, it does not change, unless it falls below the number of bottles placed in racks: it then takes that value. A bottle taken out without `order` and without a recorded purchase therefore leaves the stock the next time it is worked out.
- The destination slot must be empty, otherwise the API answers `slot_occupied`. It must also be within the bounds of an existing rack.
- `moveTo` is used alone, without `wine` or `order`. The `timestamp` is the one of the starting slot.

### Creating a tasting note

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{
    "wine": "w1",
    "template": "expert",
    "note": 92,
    "color": { "hex": "#800000" },
    "fields": {
      "introduction": { "tsplace": "Chez Paul", "tscarafage": 2 },
      "tsvisual": { "tslimpidity": "tslimpidity1" },
      "tsnose": { "tsaromas": [{ "name": "cherry", "hex": "#c9193a" }] }
    }
  }' \
  "$PLOUD/v2/cellar/tasting-notes"
```

- `template` is the name of a [template](#sheet-templates), `simple` by default. It sets the fields of the sheet and cannot be changed afterwards. `whisky` can be read, but cannot be used to create a note yet.
- `wine` is optional. If it is present, `name`, `vintage` and the color family come from the wine when you do not send them. Without `wine`, `name` is required.
- `source` is `me` by default.
- `note` goes from 1 to 100.
- `color` accepts `hex` and `ocValue`, together or separately. `#000000` is refused, because PLOC cannot tell black from a missing color.
- `fields` uses the names from [Tasting note](#tasting-note), and case matters. The template sets the section of each field: for example, `tscomments` is in `introduction` with `simple`, and in `tsending` with `expert`.
- `fields` is changed field by field: what you do not send is kept, and `null` clears a field, a section or the whole sheet. `tsaromas` is replaced as a whole.
- A choice is written with its key, or with its text in one of the PLOC languages: `"tstannin": "Firm"` stores `tstannin3`. Case does not matter, except for the choices of a custom field. In a program, prefer the key: the text may change. Sections and fields are always written with their key, or their name if they have none.
- A section or field missing from the sheet is refused with `unknown_parameter`, and a choice missing from the list with `invalid_parameter`. A number or a choice already stored by PLOC is always accepted if you send it back as it is.
- If `fields` is `null` when read, the available fields are those of the template of the note, or of `simple` if PLOUD does not know that template.
- `image` cannot be changed directly: [add](#adding-a-document) or delete a document.

### Sheet templates

A template lists the fields of a tasting sheet, in display order. PLOUD provides `simple` and `expert`. You can add your own: they only apply to your account.

| Route | Purpose |
|---|---|
| `GET /v2/cellar/tasting-note-templates` | All templates, in `items` |
| `GET /v2/cellar/tasting-note-templates/{name}` | One template |
| `POST /v2/cellar/tasting-note-templates` | Adds a template |
| `DELETE /v2/cellar/tasting-note-templates/{name}` | Deletes an added template |

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{
    "name": "quick",
    "fields": [
      {
        "t": 1,
        "f": [
          { "t": 65552, "l": "tsdate", "m": "\ue9f2" },
          { "t": 67586, "l": "tsplace", "m": "\ue900" },
          { "t": 2, "n": "INAO glass", "m": "\ue95a" }
        ]
      },
      {
        "t": 1, "n": "Pairings",
        "f": [{ "t": 64, "n": "Cheese", "o": [{ "n": "Comté" }, { "n": "Brie" }] }]
      }
    ]
  }' \
  "$PLOUD/v2/cellar/tasting-note-templates"
```

- `name`: at most 50 characters, using lowercase letters without accents, digits and hyphens. It is the name of the JSON file created next to the cellar, here `quick.json`.
- `fields` uses the format of PLOC sheets: a list of sections, each with at least one field. The JSON file holds exactly this list. To start from an existing template, read `simple` or `expert` and change their `fields`.

| Property | Meaning |
|---|---|
| `t` | Type, required. Section: `1`, or `262145` with a shortcut in PLOC. Custom field: `2` for a text, `64` for a list of choices; add `131072` for a private field |
| `l` | PLOC key, for example `tsplace` |
| `n` | Name of an element without a key |
| `m` | Icon, optional |
| `i` | Numeric identifier, optional |
| `f` | Fields of a section |
| `o` | Choices of a list, with `n` or `l`, and `h` for a color. An empty choice is added first if there is none |

- A field with a key keeps the PLOC type: copy it from `expert`. Its choices are the PLOC ones for this field, with their key. `tsintensity` accepts at most two colors (`h`).
- The `tsdate` and `tsplace` fields are required.
- A key appears only once in the template. A name appears only once in its section, ignoring case, and cannot be a PLOC key. Two sections cannot have the same name.
- A template holds no value (`v`). It has at most 100 fields, and 100 choices per list.
- When reading, `translations` gives the text of the sections, the fields and all their choices: see [Sheet texts](#sheet-texts).
- `isBuiltIn` is `true` for a template provided by PLOUD. It cannot be deleted.
- A template cannot be changed: delete it, then add it again. Each note keeps its own fields: it does not change and can still be updated, even if its template is deleted.
- An account can add at most 100 templates.
- Templates are used by the API. They are not sent to devices and cannot be written in a batch. Notes created with them synchronize normally.
- The response has the same format as other [writes](#response), with the type `tastingNoteTemplate`.

### Adding a document

A document is linked to a wine or a tasting note. Send its file as is, as `multipart/form-data`, with the other fields as JSON in `data`:

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" \
  -F 'data={ "name": "Label", "parent": { "type": "wine", "id": "w1" }, "usage": "image" }' \
  -F 'file=@label.jpg' \
  "$PLOUD/v2/cellar/documents"
```

The body can also be JSON, with the file as base64 in `content`. It is about a third larger, but it is the only way to send a file in a [batch](#batches):

```json
{
  "name": "Label",
  "parent": { "type": "wine", "id": "w1" },
  "content": "/9j/4AAQSkZJRgABAQ..."
}
```

Or give its address in `url`, and PLOUD downloads it:

```json
{
  "name": "Label",
  "parent": { "type": "tastingNote", "id": "t1" },
  "url": "https://example.com/label.jpg"
}
```

- `parent.type` is `wine` or `tastingNote`.
- The first image added to a tasting note becomes its `image`, even without `usage`. A wine only uses an image if `usage` asks for it.
- `name` is a file name, as in the apps. If it does not have the extension of the file, the server adds it: `Label` becomes `Label.jpg`. Without it, the apps could not open a PDF, for example. It also replaces tabs, line breaks and the characters `/ \ : * ? " < > |` with `-`, removes dots and spaces at the start and end, and shortens names over 240 bytes. The response contains the saved name.
- `usage` is optional. `image` makes the document the image of the wine or tasting note, `coverImage` the cover image of the wine. A document can't be both. The file must be an image. The previous image is no longer used, but its document is kept.
- Give only one file: `file`, `content` or `url`.
- The files in a request total at most 20 MB, downloads included, even in a batch. Beyond that, the API returns `document_too_large`.
- JPEG, PNG, WebP, GIF and HEIC images and PDFs are recognized from their content.
- An image over 1,024 px on a side is reduced to that size, as in the apps, and saved as JPEG. A HEIC image is always converted to JPEG, and a rotated photo is turned upright. An animated image that is reduced only keeps its first frame. Other images are kept as is, with the photo's information, such as its GPS position. `contentType`, `size`, `width`, `height` and the extension of the name are those of the saved image.
- An image over 60 million pixels, or too heavy to convert, is refused with `document_too_large`, and an image that needs converting but cannot be read with `invalid_parameter`.
- For any other file, give `contentType`. It is optional if the right type already comes from the site of `url` or from the `Content-Type` header of the `file` part.

| Resulting `type` | Accepted `contentType` |
|---|---|
| `word` | `application/msword`, `application/vnd.openxmlformats-officedocument.wordprocessingml.document` |
| `excel` | `application/vnd.ms-excel`, `application/vnd.openxmlformats-officedocument.spreadsheetml.sheet` |
| `powerPoint` | `application/vnd.ms-powerpoint`, `application/vnd.openxmlformats-officedocument.presentationml.presentation` |
| `rtf` | `application/rtf`, `text/rtf` |
| `movie` | `video/mp4`, `video/quicktime` |
| `html` | `text/html` |
| `text` | `text/plain` |
| `sound` | `audio/mpeg`, `audio/mp4`, `audio/wav` |
| `zip` | `application/zip` |

Any other file is rejected with `invalid_parameter` on `contentType`.

`url` accepts `http` and `https`, without credentials in the address. PLOUD follows at most 5 redirects and refuses private addresses and those of the server's IPv6 network. With Docker, the container can't always see that IPv6 network. All the downloads of a request must finish within 30 seconds. If one fails, the API returns `download_failed` and nothing is saved.

In a batch, all the files are read and downloaded before the first operation. An error on a file is therefore reported before one in an earlier operation.

If a reverse proxy sits in front of PLOUD, it must accept 29 MB bodies.

A document can't be edited: `PATCH` returns `type_not_editable`. To replace it, delete it and create another one, for example in the same batch.

### Batches

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{
    "operations": [
      { "action": "update", "type": "wine", "id": "w1", "timestamp": 1717264800000, "data": { "note": 92 } },
      { "action": "create", "type": "order", "data": { "wine": "w1", "consumptions": 1, "occasion": "enjoy" } },
      { "action": "update", "type": "rackItem", "id": "ri1", "timestamp": 1717264800000, "data": { "moveTo": "ri2" } },
      { "action": "delete", "type": "order", "id": "o1", "timestamp": 1714566600000 }
    ]
  }' \
  "$PLOUD/v2/cellar/batch"
```

- `action` is `create`, `update` or `delete`. Here, `type` is singular: `wine`, `order`, `rack`, `rackItem`, `tastingNote`, `owner`, `vendor`, `country`, `region`, `appellation`, `color`, `grape`, `classification`, `bottleFormat` or `document` (without `update`).
- For a creation, `id` goes next to `action`, not inside `data`.
- A batch holds 1 to 200 operations, applied in order. The same object can only appear once, so a slot cannot be emptied then filled by two operations on its `id`.
- A batch can create at most 10,000 slots, across all its racks.
- A destination slot (`moveTo`) does not count as an operation on that slot. To change it later in the same batch, send the `timestamp` read before the batch.
- The same goes for any object changed by another operation, for example the wines of a deleted owner or of a region that changes country.
- An object deleted along with another, for example a region with its country, no longer exists for the following operations: the API answers `object_not_found`.
- An operation can use an object created earlier in the batch, if you chose its `id`. To change a slot created with its rack in the same batch, send `"timestamp": 0`.
- At the first error, nothing is saved. `operation` gives the number of the operation at fault, starting at 0:

```json
{ "status": "error", "error": "invalid_parameter", "parameter": "data.wine", "operation": 1 }
```

### Synchronization

PLOUD tells PLOC 5 seconds after the last write, and at most 30 seconds after the first one. Devices then synchronize. If PLOC does not answer, the write is still saved and devices receive it at their next synchronization.

If a device changed the same object while offline, its version replaces the one from the API when it synchronizes.

### Optimize the file

The cellar file keeps its size after a deletion: the freed space is used for later additions. This route gives that space back to the disk, for example after deleting wines with their photos.

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/optimize"
```

```json
{
  "size": {
    "before": 48234496,
    "after": 31457280,
    "gain": 34.8,
    "text": "48.2 MB -> 31.5 MB (-34.8%)"
  }
}
```

- `before` and `after` are in bytes. `gain` is the share of the initial size that was freed, in %.
- `text` sums up these values for reading, always in English (1 MB = 1,000,000 bytes). For calculations or a translated display, use the numbers.
- If less than 10% of the file can be recovered, nothing is done: both sizes are the same, `gain` is 0 and `text` ends with `(unchanged)`.
- On every call, PLOUD first checks the integrity of the file, even if there is nothing to recover. If it is damaged, nothing is changed or repaired: the API answers `cellar_corrupted` and the details are in the server logs. `count` gives the number of problems found, as an indication and at most 100:

```json
{ "status": "error", "error": "cellar_corrupted", "count": 3 }
```

- The content of the cellar, the `timestamp` values and `timeLastModified` do not change. Devices have nothing to synchronize. Only `size` in the [summary](#summary) changes.
- The server temporarily needs free disk space of up to twice the size of the file, part of it in its temporary folder (the one of the container with Docker). If there is not enough, the API answers `cellar_unavailable` and the file stays intact.
- While the file is being optimized, other requests may wait or answer `cellar_unavailable`.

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
    "tslimpidity1": "Clear",
    "tslimpidity": "Limpidity"
  }
}
```

The language is chosen as described in [Language](#language).

| Key | Text |
|---|---|
| `order.occasion.{value}` | Values of `occasion` in an order |
| `wine.meals.{value}` | Values of `meals` in a wine |
| Other keys | PLOC keys, unchanged, for example `tslimpidity` for "Limpidity" and `tslimpidity1` for "Clear" |

### Language

The language is the first one found among:

1. the `language` parameter, for example `?language=en`. An unsupported language gives `invalid_parameter`;
2. the `x-ploc-language` header, for example `x-ploc-language: en`. `en-US` and `en_US` give `en`. An unsupported language is ignored;
3. the `Accept-Language` header;
4. English.

`GET /v2/translations/languages` gives the supported languages. It does not need a token and accepts no parameter.

```json
{
  "items": [
    { "code": "fr", "name": "Français", "emoji": "🇫🇷" },
    { "code": "en", "name": "English", "emoji": "🇬🇧" },
    { "code": "es", "name": "Español", "emoji": "🇪🇸" },
    { "code": "de", "name": "Deutsch", "emoji": "🇩🇪" },
    { "code": "it", "name": "Italiano", "emoji": "🇮🇹" },
    { "code": "pt", "name": "Português", "emoji": "🇵🇹" }
  ]
}
```

### Sheet texts

Responses that contain tasting sheets also give the text of their keys, in `translations`, at the root:

```json
{
  "fields": { "tsvisual": { "tslimpidity": "tslimpidity1" } },
  "translations": {
    "tsdate": "Tasting date",
    "tscolor": "Wine color",
    "tsvisual": "Visual",
    "tslimpidity": "Limpidity",
    "tslimpidity1": "Clear"
  }
}
```

- Routes: `/v2/cellar`, `/v2/cellar/tasting-notes`, `/v2/cellar/tasting-notes/{id}`, `/v2/cellar/wines/{id}`, `/v2/cellar/wines` with `include=tastingNotes`, `/v2/cellar/tasting-note-templates` and `/v2/cellar/tasting-note-templates/{name}`. They accept `language` and `x-ploc-language`.
- `translations` only contains the keys of the response, and always `tsdate` and `tscolor`. In a list, it is shared by the whole page.
- A custom name, such as `INAO glass`, is not included: show it as it is.
- `translations` is empty if PLOUD was compiled without the texts.
- Responses to writes do not contain it.

### Download the texts

The texts are built into the published versions of PLOUD. If you build PLOUD yourself, download them before each build, from the root of this repository. Without them, the route answers `translations_not_found`.

```bash
dotnet run scripts/sync-translations.cs
```

With Docker on Linux or a Mac, without the .NET SDK:

```bash
docker run --rm --user "$(id -u):$(id -g)" -e HOME=/tmp -v "$PWD":/src -w /src mcr.microsoft.com/dotnet/sdk:10.0 dotnet run scripts/sync-translations.cs
```

Then build PLOUD again. If the download fails or is incomplete, the texts already present are kept.

On a Synology NAS, run the Docker command over SSH, with `sudo` before `docker`.

## Errors

```json
{ "status": "error", "error": "invalid_parameter", "parameter": "pageSize" }
```

- `error` is only present when the server can tell the cause.
- `parameter` is only present for 400 errors. It gives the name of the parameter or field at fault.
- `operation` is only present for an error in a [batch](#batches).
- `count` is only present for `cellar_corrupted`.

| Code | `error` | Cause |
|---|---|---|
| 400 | `unknown_parameter` | Unknown parameter, or not accepted by this type |
| 400 | `invalid_parameter` | Value refused, required field missing, or parameter given twice |
| 400 | `download_failed` | The file at `url` could not be downloaded |
| 400 | `invalid_body` | Body missing, or invalid JSON or `multipart/form-data` |
| 401 | | Token missing, expired or refused |
| 403 | | Not allowed by this token, or PLOC refuses to extend or revoke it |
| 404 | `unknown_type` | Unknown type |
| 404 | `object_not_found` | Object not found |
| 404 | `template_not_found` | [Sheet template](#sheet-templates) not found |
| 404 | `content_not_found` | Document without content |
| 404 | `cellar_not_found` | No cellar on this server for this account |
| 404 | `translations_not_found` | Texts missing from this version of PLOUD |
| 404 | `api_disabled` | API v2 [disabled](configuration.md#settings) on this server: `/version` then returns `"api": false` under `features` |
| 404 | | Unknown address |
| 405 | `type_not_editable` | A document can't be edited: delete it and create another one |
| 405 | | Method not accepted |
| 409 | `object_changed` | Object changed since you read it: read it again |
| 409 | `identifier_used` | Identifier already used, including by a deleted object |
| 409 | `slot_occupied` | The slot holds a bottle: it can neither receive another one nor be deleted |
| 409 | `template_exists` | A sheet template already has this name |
| 409 | `template_read_only` | Template provided by PLOUD: it cannot be deleted |
| 409 | `too_many_templates` | The account already has 100 sheet templates |
| 413 | `body_too_large` | Body larger than 1 MB, or 29 MB for `documents` and `batch` |
| 413 | `document_too_large` | More than 20 MB of files in the request, or an image that is too large |
| 415 | `invalid_body` | `Content-Type` header missing or other than `application/json` (`multipart/form-data` is only accepted by `POST /v2/cellar/documents`) |
| 500 | `cellar_corrupted` | Cellar file damaged, found by [`optimize`](#optimize-the-file): trying again does not help, check the server logs |
| 503 | `cellar_unavailable` | Cellar locked or unreadable: try again later. If the error persists, check the server logs. |
| 503 | | Authorization temporarily impossible: try again later |

Parameter names are case-sensitive: `pageSize`, not `pagesize`.

## Privacy

Responses must not be cached (`Cache-Control: no-store`), except the SDK file. With the default settings, PLOUD does not write the searched text to its logs. Your web server or proxy, however, may record the full address of each request, including `q`: IIS often does. Turn off query string logging if you want to avoid this.
