# API v2

🌐 [English](../en/api-v2.md) | **Français**

L'API v2 permet de lire et de modifier une cave depuis un client web, un script ou un assistant. Elle renvoie du JSON.

Les exemples utilisent un serveur et un token fictifs :

```bash
PLOUD="https://ploud.example.com"
TOKEN="token-fictif"
```

Pour un front web, le [SDK JavaScript](sdk-js.md) couvre toute l'API.

## Postman

Le fichier [openapi-v2.yaml](../openapi-v2.yaml) décrit toutes les routes au format OpenAPI, en anglais. Postman, Bruno et Insomnia savent l'importer.

Dans Postman :

1. Choisissez **Import**, puis le fichier, puis **Postman Collection**.
2. Dans les réglages d'import, choisissez **Example** pour les paramètres et **Tags** pour les dossiers, et désactivez les paramètres facultatifs. Sinon, Postman envoie tous les filtres à la fois.
3. Dans les variables de la collection, mettez l'adresse de votre serveur dans `baseUrl` et votre token dans `bearerToken`.

Les identifiants comme `w1` sont des exemples : remplacez-les par ceux de votre cave. Les requêtes d'écriture modifient votre vraie cave.

## Authentification

Envoyez votre token PLOUD dans l'en-tête `Authorization` de chaque requête, sauf pour les [traductions](#traductions) et le [SDK](sdk-js.md). Il n'est accepté nulle part ailleurs, ni dans l'adresse ni dans un cookie.

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar"
```

- Un token donne accès à une seule cave, celle de son compte.
- Un token `read` ou `write` permet de lire. Il faut un token `write` pour [écrire](#écrire-dans-la-cave).

| Route | Rôle |
|---|---|
| `GET /v2/token` | Droit du token (`access`) et date d'expiration (`expires`) |
| `POST /v2/token/renew` | Prolonge le token |
| `POST /v2/token/revoke` | Révoque le token |

### Connecter un utilisateur

Un front web obtient un token auprès de PLOC, sans passer par votre serveur. Le [SDK](sdk-js.md#connexion) s'en charge. Sans lui :

1. Créez deux valeurs aléatoires, `state` (256 caractères au maximum) et `verifier` (43 à 128 caractères), et gardez-les dans l'onglet. Calculez `challenge`, le SHA-256 de `verifier` en base64url sans `=`.
2. Ouvrez `https://api.PLOC.co/v1/sdk/auth?redirect_uri=…&state=…&access=read&challenge=…` dans le navigateur. `access` vaut `read` ou `write`. `redirect_uri` est votre page, en `https` avec un nom de domaine.
3. La personne revient sur `redirect_uri` avec `#code=…&state=…`, ou `#error=access_denied&state=…` si elle a refusé. Vérifiez que `state` est bien le vôtre.
4. Envoyez `{ "Code": "…", "Verifier": "…", "Redirect_Uri": "…" }` en `POST` à `https://api.PLOC.co/v1/sdk/token`, avec la même adresse `redirect_uri`. La réponse contient `ploud_token`, `access`, `expires` et `server`. Une erreur 400 signifie que le code est refusé, et 503 que PLOC est indisponible.
5. Vérifiez que `server` est l'adresse de votre serveur avant de lui envoyer le token : le compte peut être rattaché à un autre serveur PLOUD.

### Depuis un navigateur

Une page de n'importe quel site peut appeler l'API v2 et `/version` (CORS). Le token reste nécessaire. Seuls les en-têtes `Authorization`, `Content-Type` et `x-ploc-language` sont acceptés, et `Content-Disposition` est lisible dans la réponse.

| Route | Rôle |
|---|---|
| `GET /v2/sdk/ploud.js` | Le [SDK JavaScript](sdk-js.md), sans token |
| `GET /v2/sdk/version` | Sa version, par exemple `{ "version": "2.0.0" }`, sans token |

## Routes de la cave

| Route | Réponse |
|---|---|
| `GET /v2/cellar` | Résumé : nombre d'objets de chaque type, derniers vins, dernières entrées et sorties de bouteilles, dernières dégustations |
| `GET /v2/cellar/{type}` | Une page d'objets |
| `GET /v2/cellar/{type}/{id}` | Un objet |
| `GET /v2/cellar/stats/wines` | [Statistiques](#statistiques) sur les vins et les bouteilles |
| `GET /v2/cellar/stats/orders` | [Statistiques](#mouvements) sur les achats et les sorties |
| `GET /v2/cellar/stats/racks` | [Statistiques](#casiers) sur le remplissage des casiers |
| `GET /v2/cellar/stats/tasting-notes` | [Statistiques](#dégustations) sur les notes de dégustation |
| `GET /v2/cellar/tasting-note-templates` | [Modèles de fiche](#modèles-de-fiche) de dégustation |
| `GET /v2/cellar/issues` | [Anomalies](#anomalies) de la cave |
| `GET /v2/cellar/documents/{id}/content` | Le fichier d'un document |

Dans l'adresse, les types s'écrivent toujours au pluriel et en minuscules :

| Type | Contenu | Filtres | `q` | Ordre |
|---|---|---|---|---|
| `wines` | Vins | `wine`, `country`, `region`, `appellation`, `classification`, `color`, `vintage`, `bottleFormat`, `owner`, `isFavorite`, `phase`, `grape`, `meal`, `tag`, `inStock` | Oui | Nom |
| `racks` | Casiers | | Oui | Nom |
| `rack-items` | Emplacements des casiers | Ceux des [casiers](#casiers) | Non | Identifiant du casier, ligne, colonne |
| `tasting-notes` | Notes de dégustation | Ceux des [dégustations](#dégustations) | Oui | Date, la plus récente d'abord |
| `orders` | Entrées et sorties de bouteilles | Ceux des [mouvements](#mouvements) | Non | Date, la plus récente d'abord |
| `documents` | Photos et fichiers | `parent` | Oui | Nom |
| `countries` | Pays | | Oui | Nom |
| `regions` | Régions | `country` | Oui | Nom |
| `appellations` | Appellations | `region`, `country` | Oui | Nom |
| `classifications` | Classements | | Oui | Nom |
| `colors` | Couleurs de vin | | Oui | Nom |
| `grapes` | Cépages | | Oui | Nom |
| `bottle-formats` | Formats de bouteille | | Oui | Nom |
| `owners` | Domaines et propriétaires | | Oui | Nom |
| `vendors` | Vendeurs | | Oui | Nom |

## Résumé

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
        "color": { "id": "8024", "name": "Rouge", "hex": "#c9193a", "ocValue": "red" },
        "country": { "id": "2584", "name": "France" },
        "region": { "id": "2686", "name": "Bordeaux" },
        "appellation": { "id": "2719", "name": "Margaux" },
        "classification": null,
        "bottleFormat": { "id": "7585", "name": "Bouteille" },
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
          "color": { "id": "8024", "name": "Rouge", "hex": "#c9193a", "ocValue": "red" }
        }
      }
    ],
    "tastingNotes": [
      {
        "id": "t1",
        "name": "Première note",
        "vintage": 2018,
        "date": "2024-06-01T18:00:00Z",
        "note": 92,
        "mood": "happy",
        "color": { "r": 128, "g": 0, "b": 0, "hex": "#800000", "ocValue": "red" },
        "fields": {
          "introduction": {
            "tsplace": "Chez Paul",
            "tspeople": "Anne, Marc",
            "tsmeals": "Agneau, Gratin",
            "tscomments": "Très élégant"
          }
        },
        "wine": {
          "id": "w1",
          "name": "Château Exemple",
          "vintage": 2018,
          "color": { "id": "8024", "name": "Rouge", "hex": "#c9193a", "ocValue": "red" }
        }
      }
    ]
  }
}
```

- `currency` : devise choisie dans PLOC (code ISO à 3 lettres). C'est aussi celle de `estimatePrice`. Si aucune n'a été choisie, l'API renvoie `EUR`, alors que PLOC utilise la devise de l'appareil.
- `timeLastModified` : dernière modification de la cave sur le serveur. Si cette date n'a pas changé, inutile de tout relire.
- `size` : taille du fichier de la cave sur le serveur, en octets.
- `counts` : `wines` compte les fiches de vin, `bottles` additionne leurs bouteilles.
- `stats` : les principaux chiffres de la cave. Pour les détailler, utilisez les routes de [statistiques](#statistiques).
  - `wines` : seulement les vins qui ont au moins une bouteille. `count` compte ces vins, et `phases` leurs bouteilles par [phase de garde](#phase-de-garde). `none` : phase inconnue.
  - `racks` : emplacements occupés, capacité et emplacements vides des [casiers](#casiers).
  - `purchases` : entrées. `bottles` compte toutes les bouteilles entrées, y compris les corrections d'inventaire, et `spent` seulement celles dont le prix est renseigné, par devise.
  - `consumptions` : sorties. `orders` compte les mouvements et `bottles` les bouteilles sorties, y compris les ventes (`sale`), les pertes (`beurk`) et les corrections d'inventaire (`inventory`) : `occasions` les répartit par [occasion](#commande). Un mouvement qui a des entrées et des sorties compte aussi dans `purchases`.
  - `tastingNotes` : notes de dégustation de toutes les sources. `averageNote` est la moyenne des `rated` notes chiffrées, ou `null`.
  - `month` et `year` : le mois et l'année en cours, jusqu'à aujourd'hui. `lastMonth` : le mois précédent, en entier. `last12Months` : les 12 derniers mois. `from` et `to` sont inclus, et peuvent être passés à `/v2/cellar/stats/orders` et `/v2/cellar/stats/tasting-notes`.
  - Les jours suivent `UTC`. Pour un autre fuseau horaire, ajoutez par exemple `?timeZone=Europe/Paris`. Seuls `timeZone` et [`language`](#langue) sont acceptés.
- `latest` : les 5 derniers objets de chaque type, le plus récent d'abord. Pour tout lire, utilisez les routes de la cave.
  - `wines` : les dernières fiches de vin créées.
  - `orders` : les dernières entrées et sorties de bouteilles, selon leur date.
  - `tastingNotes` : les dernières dégustations, selon leur date. `vintage` est le millésime dégusté et `color` la couleur observée. `fields` est décrit dans [Note de dégustation](#note-de-dégustation). `tspeople` est un champ privé : évitez de l'afficher publiquement. Les textes des clés sont dans [`translations`](#textes-des-fiches), à la racine de la réponse.
  - Le `wine` d'une commande ou d'une dégustation donne aussi le millésime et la couleur de la fiche. Si le vin a été supprimé, seul `id` est renseigné.
  - Dans `latest`, la couleur d'un vin contient aussi `hex` et `ocValue`, la famille de couleur (`red`, `white`, `rose`, `champagne`, `misc` ou `sweet`).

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

- `page` commence à **1**. Valeur par défaut : 1.
- `pageSize` va de 1 à 200. Valeur par défaut : 50.
- Pour tout lire, avancez jusqu'à `totalPages`.
- Une page au-delà de la dernière renvoie une liste vide.
- Si `totalItems` change entre deux pages, la cave a été modifiée : recommencez à la page 1.

## Filtres

Les filtres se combinent entre eux et avec `q`. Tous doivent être respectés.

| Filtre | Valeur |
|---|---|
| `country`, `region`, `appellation`, `classification`, `color`, `bottleFormat`, `owner`, `rack`, `wine`, `parent` | Identifiant de l'objet |
| `vintage` | Année, de 1 à 9999 |
| `isFavorite` | `true` ou `false` |
| `phase` | [Phase de garde](#phase-de-garde) : `tooYoung`, `ready`, `apogee` ou `past` |
| `grape`, `tag` | Nom du cépage ou du tag, sans tenir compte des accents ni des majuscules |
| `meal` | Une valeur de [`meals`](#vin), par exemple `redMeat` |
| `inStock` | `true` : au moins une bouteille ; `false` : aucune |

Les vins rouges en stock d'une région, par exemple :

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/wines?region=2686&color=8024&inStock=true"
```

Pour la liste et les statistiques des vins, des emplacements, des dégustations et des mouvements :

- Un filtre accepte plusieurs valeurs séparées par des virgules, sauf `inStock`, `direction`, `place` et `aroma` : `phase=ready,apogee` donne les vins qui sont dans l'une ou l'autre phase.
- `none` donne les vins où le champ n'est pas renseigné, par exemple `region=none`. Il ne s'applique pas à `wine`, `isFavorite` et `inStock`. Un tag ou un nom qui s'écrit exactement `none` ne peut donc pas servir de filtre.
- `phaseYear` calcule `phase` pour une autre année que l'année en cours. Il n'est accepté que pour les vins et les emplacements.
- `timeZone` donne le fuseau horaire des dates et de l'année en cours, par exemple `Europe/Paris`. Valeur par défaut : `UTC`.

Les routes de [statistiques](#statistiques) acceptent les mêmes filtres : pour afficher ce que compte un groupe, passez son `id` ou sa valeur à la liste. Les bouteilles sorties en mai 2026, par exemple :

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/orders?direction=out&from=2026-05-01&to=2026-05-31&timeZone=Europe/Paris"
```

Pour les objets, utilisez toujours l'identifiant, pas le nom. Pour le trouver, cherchez l'objet avec `q`. Un identifiant inconnu donne une liste vide.

## Recherche

`q` cherche dans le nom, et aussi dans la cuvée pour les vins.

```bash
curl -G -H "Authorization: Bearer $TOKEN" --data-urlencode "q=chateau margaux" "$PLOUD/v2/cellar/wines"
```

- Les accents et les majuscules ne comptent pas.
- Tous les mots doivent être présents, dans n'importe quel ordre.
- Le texte doit contenir de 2 à 100 caractères.

## Statistiques

`GET /v2/cellar/stats/wines` compte les vins et les bouteilles, et peut les répartir en groupes.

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
      "color": { "id": "8024", "name": "Rouge", "hex": "#c9193a", "ocValue": "red" },
      "wines": 104,
      "bottles": 512,
      "unracked": 380,
      "estimateValue": 14200,
      "estimatedBottles": 430
    }
  ]
}
```

| Mesure | Contenu |
|---|---|
| `wines` | Fiches de vin, y compris celles sans bouteille : ajoutez `inStock=true` pour les écarter |
| `bottles` | Bouteilles en cave |
| `unracked` | Bouteilles qui ne sont rangées dans aucun casier |
| `estimateValue` | `estimatePrice` multiplié par les bouteilles, dans la devise `currency`. `null` si aucun prix n'est renseigné |
| `estimatedBottles` | Bouteilles prises en compte dans `estimateValue` |

| Paramètre | Effet |
|---|---|
| `groupBy` | Un ou deux axes séparés par une virgule, dont un seul parmi `grape`, `meal` et `tag`. Sans lui, seul `total` est rempli |
| `sort` | Classe les groupes selon une mesure, de la plus grande à la plus petite |
| `limit` | Nombre maximal de groupes. `groupCount` donne le nombre total |
| `inStock`, `timeZone`, `phaseYear` | Comme les [filtres](#filtres) des vins |

Axes : `wine`, `country`, `region`, `appellation`, `classification`, `color`, `vintage`, `bottleFormat`, `owner`, `isFavorite`, `phase`, `grape`, `meal` et `tag`. Chaque axe est aussi un filtre, avec les mêmes valeurs que pour la liste des vins. Pour afficher les vins d'un groupe, passez donc son `id` ou sa valeur à `/v2/cellar/wines`.

- Un axe à `null` regroupe les vins où il n'est pas renseigné. Si l'objet a été supprimé, seul `id` est renseigné.
- La somme des groupes est égale à `total`, sauf si `overlapping` vaut `true`. Les groupes vides ne sont pas renvoyés.
- `overlapping` vaut `true` avec `grape`, `meal` et `tag` : un vin qui a plusieurs cépages compte dans chacun d'eux, mais une seule fois dans `total`.
- Si un axe est aussi utilisé comme filtre, seuls les groupes demandés sont renvoyés : `groupBy=tag&tag=garde` ne donne que `garde`.
- `grape` et `tag` sont lus dans les textes `grapes` et `tags` du vin, séparés par des virgules. Les pourcentages des cépages sont ignorés. Si un nom est écrit de plusieurs façons, le groupe porte la plus fréquente.
- Sans `sort`, les millésimes sont croissants, les phases vont de `tooYoung` à `past` et les autres axes sont classés par nombre de bouteilles. `null` est toujours en dernier.
- `page`, `pageSize`, `q` et `include` ne sont pas acceptés.

### Phase de garde

`phase` compare les périodes du vin à l'année en cours, ou à `phaseYear`. Les limites viennent de `drinkPeriod` ou, à défaut, de `apogee`.

| Phase | Année |
|---|---|
| `apogee` | Dans l'apogée, si son début et sa fin sont renseignés |
| `tooYoung` | Avant la période |
| `past` | Après la période |
| `ready` | Dans la période, hors apogée |
| `null` | Aucune période, ou périodes incohérentes |

Les bouteilles qui seront à leur apogée en 2028, par région :

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/stats/wines?groupBy=region&phase=apogee&phaseYear=2028&inStock=true"
```

Les accords des vins à boire maintenant :

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/stats/wines?groupBy=meal&phase=ready,apogee&inStock=true"
```

### Mouvements

`GET /v2/cellar/stats/orders` compte les achats, les sorties et les dépenses. `groupBy`, `sort` et `limit` fonctionnent comme pour les vins, et les filtres sont ceux de la liste `/v2/cellar/orders`.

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

| Mesure | Contenu |
|---|---|
| `orders` | Mouvements enregistrés |
| `purchases` | Bouteilles entrées |
| `consumptions` | Bouteilles sorties |
| `spent` | Montant des achats, une ligne par devise. `bottles` et `averageUnitPrice` ne tiennent compte que des achats dont le prix est renseigné |
| `lastDate` | Date du dernier mouvement |

| Paramètre | Effet |
|---|---|
| `from`, `to` | Premier et dernier jour inclus, au format `2026-01-31`. Si `from` est après `to`, `to` est refusé |
| `direction` | `in` ne compte que les achats, `out` que les sorties |
| `timeZone` | Fuseau horaire des jours, des mois et des années. `UTC` par défaut |

Axes : ceux des vins, plus `year`, `month` (`2026-01`), `occasion` et `vendor`. Chaque axe est aussi un filtre.

- Les montants de devises différentes ne sont jamais additionnés. `currency` vaut `null` si la devise n'est pas renseignée.
- `spent` ne peut pas servir à `sort`.
- Les mouvements sans date sont regroupés sous `null`. Avec `from` ou `to`, ils ne sont pas comptés.
- `phase` est calculée pour l'année du mouvement : elle indique si le vin était prêt quand il a été bu. `phaseYear` n'est pas accepté.
- Les axes du vin viennent de la fiche actuelle. Si elle a été supprimée, ils valent `null`, sauf `wine`.
- Sans `sort`, les années et les mois sont croissants, et les autres axes sont classés par nombre de bouteilles entrées et sorties.

Les sorties par occasion :

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/stats/orders?groupBy=occasion&direction=out"
```

### Casiers

`GET /v2/cellar/stats/racks` compte les emplacements des casiers. `groupBy`, `sort` et `limit` fonctionnent comme pour les vins, et les filtres sont ceux de la liste `/v2/cellar/rack-items`.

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
    { "rack": { "id": "r1", "name": "Mur" }, "wines": 31, "occupied": 52, "capacity": 72, "free": 20 }
  ]
}
```

| Mesure | Contenu |
|---|---|
| `wines` | Vins différents. Un vin rangé dans deux casiers compte dans chacun, mais une seule fois dans `total` |
| `occupied` | Emplacements qui contiennent un vin |
| `capacity` | Lignes multipliées par colonnes |
| `free` | Emplacements vides |

Axes : ceux des vins, plus `rack` et `rackItemTag`, les tags des emplacements. Chaque axe est aussi un filtre. `timeZone` et `phaseYear` sont acceptés, comme pour les vins.

- `rackItemTag` lit les `tags` de l'emplacement, et `tag` ceux du vin. `rackItemTag` compte parmi les axes à plusieurs valeurs : il met `overlapping` à `true` et ne se croise pas avec `grape`, `meal` ou `tag`.
- Avec `rackItemTag`, `capacity` et `free` ne comptent que les emplacements qui portent ce tag.
- Un emplacement vide n'a pas de vin. Dès qu'un axe du vin est utilisé, comme axe ou comme filtre, seuls les emplacements occupés sont comptés, et `capacity` et `free` valent `null`.
- Sans `sort`, les groupes sont classés par `occupied`. `sort=capacity` et `sort=free` sont refusés avec un axe du vin.
- Un emplacement dont le vin a été supprimé est compté dans `occupied`.
- Un emplacement compte pour une bouteille.
- `occupied` plus `free` peut dépasser `capacity` si des emplacements sont hors du casier, par exemple après avoir réduit sa taille.

Les tags des vins rangés dans un casier :

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/stats/racks?groupBy=tag&rack=r1"
```

Les tags d'emplacement de deux casiers :

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/stats/racks?groupBy=rack,rackItemTag&rack=r1,r2"
```

### Dégustations

`GET /v2/cellar/stats/tasting-notes` compte les notes de dégustation et calcule leur moyenne. `groupBy`, `sort` et `limit` fonctionnent comme pour les vins, `from`, `to` et `timeZone` comme pour les [mouvements](#mouvements). Les filtres sont ceux de la liste `/v2/cellar/tasting-notes`.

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

| Mesure | Contenu |
|---|---|
| `tastingNotes` | Notes de dégustation |
| `rated` | Celles qui ont une note chiffrée |
| `averageNote`, `minNote`, `maxNote` | Note moyenne, la plus basse et la plus haute. `null` si aucune n'est chiffrée |
| `lastDate` | Date de la dernière dégustation |

Axes : ceux des vins, plus `year`, `month`, `mood`, `source`, `template` et :

| Axe | Contenu |
|---|---|
| `tastingNoteVintage` | Millésime dégusté. `vintage` est celui de la fiche du vin |
| `place` | Lieu. Comme il peut contenir une virgule, son filtre n'accepte qu'une valeur |
| `person` | Personnes présentes |
| `tastingNoteMeal` | Plats, lus dans `tsmeals`. `meal` est l'accord conseillé sur la fiche du vin |
| `aroma` | Arômes de la fiche de dégustation. Son filtre n'accepte qu'une valeur |

Chaque axe est aussi un filtre.

- `person`, `tastingNoteMeal` et `aroma` ont plusieurs valeurs : ils mettent `overlapping` à `true` et ne se croisent ni entre eux, ni avec `grape`, `meal` ou `tag`.
- `place`, `person`, `tastingNoteMeal` et `aroma` sont du texte libre. Les accents et les majuscules ne comptent pas.
- `phase` est calculée pour l'année de la dégustation. `phaseYear` n'est pas accepté.
- Les notes sans date sont regroupées sous `null`. Avec `from` ou `to`, elles ne sont pas comptées.
- `template` vaut `null` pour les modèles personnalisés.
- Sans `sort`, les années, les mois et `tastingNoteVintage` sont croissants, et les autres axes sont classés par nombre de notes.
- `averageNote` mélange toutes les sources. Pour vos propres notes, ajoutez `source=me`.

> `person` donne des noms de personnes, que PLOC considère comme privés : évitez de les afficher publiquement. Un filtre comme `person=Anne` ou `place=Chez Paul` fait partie de l'adresse, qui peut être enregistrée dans les journaux de votre serveur ou de votre proxy.

Avec qui vous dégustez le plus :

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/stats/tasting-notes?groupBy=person&source=me"
```

## Anomalies

`GET /v2/cellar/issues` vérifie la cohérence de la cave et renvoie une [page](#pages) d'anomalies. Rien n'est modifié ni corrigé.

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/issues?severity=error,warning&pageSize=2"
```

```json
{
  "items": [
    {
      "code": "missing-image",
      "severity": "error",
      "object": { "type": "wine", "id": "w1", "name": "Château Exemple", "vintage": 2018, "color": { "id": "8024", "name": "Rouge" } },
      "details": { "field": "coverImage", "document": "d1" }
    },
    {
      "code": "stock-mismatch",
      "severity": "warning",
      "object": { "type": "wine", "id": "w1", "name": "Château Exemple", "vintage": 2018, "color": { "id": "8024", "name": "Rouge" } },
      "details": { "actual": 6, "expected": 5, "purchases": 6, "consumptions": 1, "racked": 2 }
    }
  ],
  "page": 1,
  "pageSize": 2,
  "totalItems": 2,
  "totalPages": 1
}
```

`severity` vaut `error` (donnée perdue ou inutilisable), `warning` (donnée douteuse) ou `info`. Les anomalies sont classées dans cet ordre, puis par code.

| `code` | `severity` | Anomalie | `details` |
|---|---|---|---|
| `invalid-stock` | `error` | Stock négatif, ou inférieur au nombre de bouteilles rangées | `bottles`, `racked` |
| `stock-mismatch` | `warning` | Stock différent de celui que donnent les entrées, les sorties et les casiers | `actual`, `expected`, `purchases`, `consumptions`, `racked` |
| `unsupported-inventory-mode` | `info` | Vin dont `inventoryMode` n'est pas `automatic` | `inventoryMode` |
| `broken-reference` | `error` | Lien vers un objet qui n'existe pas, par exemple un document dont le vin, la note de dégustation, l'entrée ou la sortie a été supprimé | `field`, `id` |
| `missing-parent` | `warning` | Entrée ou sortie sans vin, emplacement sans casier, document sans parent, sauf les dossiers et les images utilisées par un vin ou une note de dégustation | `field` |
| `empty-order` | `info` | Mouvement sans aucune bouteille entrée ni sortie | |
| `missing-name` | `warning` | Vin sans nom | |
| `missing-region` | `warning` | Appellation sans région, ou vin avec une appellation mais sans région | `field`, et `expected` pour un vin |
| `missing-country` | `warning` | Région sans pays, ou vin avec une région mais sans pays | `field`, et `expected` pour un vin |
| `place-mismatch` | `warning` | Vin dont la région n'est pas celle de l'appellation, ou dont le pays n'est pas celui de la région | `field`, `actual`, `expected` |
| `missing-image` | `error` | `image` ou `coverImage` d'un vin, ou `image` d'une note de dégustation : le document n'existe pas | `field`, `document` |
| `empty-image` | `error` | Même champ : le document n'a pas de contenu | `field`, `document` |
| `invalid-image` | `warning` | Même champ : le document n'est pas une image | `field`, `document` |
| `empty-document` | `warning` | Document sans contenu, sauf les dossiers | |
| `duplicate-position` | `warning` | Plusieurs bouteilles à la même place d'un casier, sauf dans les emplacements `box` | `row`, `column`, `ids` |
| `outside-rack` | `warning` | Emplacement hors des limites de son casier | `row`, `column`, `rows`, `columns` |
| `unreadable-object` | `error` | Objet dont un champ est illisible. Il peut empêcher la lecture de toute sa liste (`cellar_unavailable`) | `fields` |
| `deleted-object` | `error` | Objet présent mais marqué comme supprimé : la synchronisation ignore les modifications d'un appareil qui n'a pas encore reçu la suppression | |
| `ambiguous-identifier` | `warning` | Identifiants du même type qui ne diffèrent que par les majuscules | `ids` |
| `invalid-value` | `warning` | Valeur hors limites, par exemple une note supérieure à 100, un prix négatif ou une devise incorrecte | `field`, `value` |
| `reversed-period` | `warning` | `drinkPeriod`, `apogee` ou `service` dont le début dépasse la fin | `field`, `from`, `to` |
| `future-timestamp` | `warning` | `timestamp` en avance de plus d'un jour | `timestamp` |
| `unused` | `info` | Région ou appellation sans aucun vin, vendeur sans aucune entrée ni sortie. Le catalogue fourni par PLOC n'est pas signalé | |

- `code`, `type` et `severity` filtrent les anomalies et acceptent plusieurs valeurs séparées par des virgules. `type` est au singulier, comme dans `object` : `type=wine,rackItem`.
- `type` accepte aussi `globalParameter`, un réglage de la cave comme la devise. Illisible, il bloque le résumé et les statistiques des vins.
- Pour un vin, `object` contient aussi `vintage`, le millésime, et `color`, la couleur. Ces deux propriétés sont absentes si elles ne sont pas renseignées, et pour les autres types. Le nom de `color` vaut `null` si la couleur n'existe plus.
- Un même objet peut avoir plusieurs anomalies.
- `fields` donne les noms internes des champs, qui peuvent différer de ceux de l'API.
- Pour `stock-mismatch`, `expected` est le stock que PLOUD calcule à partir des mouvements et des casiers. C'est de cette valeur, et non de `actual`, que partira la prochaine entrée ou sortie créée par l'API. S'il est trop bas, il manque sans doute une entrée : ajoutez-la d'abord.
- Pour `missing-region` et `missing-country`, `expected` est la région de l'appellation ou le pays de la région. Il vaut `null` s'il est inconnu.
- Un stock sans aucune entrée ni sortie n'est pas un `stock-mismatch` : PLOUD le conserve.
- `details` vaut `null` s'il n'y a rien à préciser.

## Format des réponses

- **Valeur absente :** `null`. Une note, un millésime, un prix, un degré ou une température à 0 dans l'application est considéré comme non renseigné.
- **Dates :** ISO 8601 en UTC, par exemple `2024-05-01T12:30:00Z`.
- **Référence :** `{ "id": "2584", "name": "France" }`. `name` vaut `null` si l'objet a été supprimé.
- **Texte prédéfini :** une valeur inconnue du serveur donne `null`.

Tous les objets ont `id`, `name`, `timeCreated`, `timeLastModified` et `timestamp`. `timestamp` est la version de l'objet : il change à chaque modification et sert à [écrire](#modifier).

### Vin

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
  "color": { "id": "8024", "name": "Rouge" },
  "bottleFormat": { "id": "7585", "name": "Bouteille" },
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
  "language": "fr",
  "location": null,
  "image": { "id": "d1", "width": 800, "height": 600 },
  "coverImage": null,
  "rackItems": [
    {
      "id": "ri1",
      "rack": { "id": "r1", "name": "Mur" },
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
      "vendor": { "id": "v1", "name": "Caviste" },
      "comments": null,
      "timestamp": 1714566600000
    }
  ],
  "tastingNotes": [
    {
      "id": "t1",
      "name": "Première note",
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

- `rackItems`, `orders`, `tastingNotes` et `documents` sont toujours présents dans le détail d'un vin. Dans une liste, demandez-les avec `include` :

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/wines?inStock=true&include=rackItems,orders,tastingNotes,documents"
```

- Chaque élément de `tastingNotes` contient ses `fields`, décrits dans [Note de dégustation](#note-de-dégustation). Les textes des clés sont dans [`translations`](#textes-des-fiches).
- `note` va de 1 à 100.
- `apogee` et `drinkPeriod` sont des années ; `service` est la température de service en °C.
- `isPreSheet` : `true` tant que PLOC n'a pas fini de créer la fiche demandée. Ses informations peuvent être incomplètes.
- `inventoryMode` : `automatic` ou `manual`.
- `grapes` : cépages séparés par des virgules, avec leur pourcentage s'il est connu. PLOC n'écrit que le nom pour un cépage unique à 100 %.
- `meals` : `aperitif`, `soup`, `starter`, `charcuterie`, `seafood`, `fish`, `whiteMeat`, `game`, `poultry`, `redMeat`, `dishesAndVegetables`, `cheese`, `dessert`, `spicy`.
- `image` et `coverImage` : `id` est l'identifiant d'un document.

### Casier et emplacement

- **Casier :** `model`, `rows`, `columns`, `gridLabel`, `gridDirection`, `gridCustomNaming`, `intervals`, `comments`.
- **Emplacement :** `rack`, `wine`, `row`, `column`, `caption`, `shape`, `display`, `contentAlignment`, `tags`, `qrCode`. `wine` vaut `null` si l'emplacement est vide.

`row` et `column` commencent à **0**, contrairement à `page`. Pour afficher un emplacement, utilisez plutôt `caption`, l'étiquette de PLOC : `{ "full": "3;F", "row": "3", "column": "F" }`. Elle vaut `null` si le casier n'affiche pas d'étiquettes. Elle est calculée à partir du casier :

- `gridLabel` : `none`, `bothLetter`, `bothNumeric`, `xLetterYNumber` (lettres pour les colonnes, nombres pour les lignes) ou `xNumberYLetter`.
- `gridDirection` : `default`, `reverseX`, `reverseY` ou `reverseXY`. Un axe inversé se compte depuis la fin.
- `gridCustomNaming` décale la première étiquette : `{ "x": 2, "y": 0 }`, avec `x` pour les colonnes et `y` pour les lignes.
- `intervals` : espacements ajoutés dans le casier, par exemple `{ "type": "row", "value": 2 }`. `type` vaut `row` ou `column`, et `value` est la ligne ou la colonne concernée, à partir de 0.

Pour un emplacement :

- `shape` : `round`, `square`, `hexagon`, `box` ou `custom`.
- `display` : `default`, `small` ou `large`.
- `contentAlignment` : `topLeft`, `topCenter`, `topRight`, `middleLeft`, `middleCenter`, `middleRight`, `bottomLeft`, `bottomCenter`, `bottomRight`.

### Commande

`wine`, `vendor`, `date`, `purchases`, `consumptions`, `unitPrice`, `amount`, `currency`, `occasion`, `comments`, `productUrl`.

- `unitPrice` : `null` si le prix n'est pas renseigné.
- `amount` : `unitPrice` multiplié par `purchases`, arrondi à 2 décimales.
- `occasion` : `enjoy`, `party`, `gift`, `sale`, `beurk`, `vindredi`, `because`, `inventory`, `ephemeralCovid`.

### Note de dégustation

`wine`, `date`, `note`, `vintage`, `mood`, `color`, `template`, `fields`, `source`, `sourceName`, `language`, `location`, `image`.

- `mood` : `nasty`, `blah`, `angry`, `banal`, `surprised`, `happy`, `love`.
- `source` : `me`, `professional`, `winery`, `plocr` (un utilisateur de PLOC), `paid`.
- `color` : couleur observée, par exemple `{ "r": 128, "g": 0, "b": 0, "hex": "#800000", "ocValue": "red" }`. `r`, `g`, `b` et `hex` valent `null` si aucune couleur n'a été choisie.
- `ocValue` : famille de couleur du vin, `red`, `white`, `rose`, `champagne`, `misc` ou `sweet`. `red` peut aussi vouloir dire que la famille n'a pas été enregistrée.
- `template` : modèle de fiche, `simple`, `expert`, `whisky` ou le nom d'un [modèle ajouté](#modèles-de-fiche). `null` si PLOUD ne le reconnaît pas.
- `fields` : contenu de la fiche, rangé par section, ou `null` si la note n'a pas encore de fiche.

```json
{
  "introduction": { "tsplace": "Chez Paul", "tspeople": "Anne, Marc", "tscarafage": 2, "Verre INAO": "Oui" },
  "tsvisual": { "tsintensity": "tsintensity3", "tslimpidity": null },
  "tsnose": { "tsaromas": [{ "name": "cerise", "hex": "#c9193a" }] },
  "tsending": { "tscomments": "Très élégant" }
}
```

- Une section, un champ ou un choix porte sa clé PLOC, ou son nom s'il n'a pas de clé, comme `Verre INAO`. Une section sans clé ni nom s'appelle `introduction`.
- Les sections de PLOC sont `tsvisual` (visuel), `tsnose` (nez), `tsstuffy` (bouche), `tsending` (conclusion) et `tsintroduction`.
- Tous les champs de la fiche sont présents : `null` veut dire que le champ n'est pas rempli. La date et la couleur n'y figurent pas : elles sont dans `date` et `color`.
- Un champ personnalisé peut être un texte ou une liste de choix. Si deux champs d'une section portent le même nom, seul le premier est renvoyé. Les autres types personnalisés ne sont pas renvoyés, mais l'API les conserve.
- Plusieurs personnes ou plusieurs plats sont séparés par des virgules. PLOC considère `tspeople` comme un champ privé : évitez de l'afficher publiquement.
- `translations` donne le texte des clés de la réponse : voir [Textes des fiches](#textes-des-fiches).

| Clé | Champ | Valeur |
|---|---|---|
| `tsplace` | Lieu | Texte |
| `tspeople` | Personnes présentes | Texte |
| `tsmeals` | Plats | Texte |
| `tscomments` | Commentaire | Texte |
| `tswhiskytype` | Type de whisky | Texte |
| `tscarafage` | Carafage | Heures, entier de 1 à 48 |
| `tsservice` | Température de service | °C, au-dessus de 0 et jusqu'à 100 |
| `tscaudalie` | Caudalies | Secondes, entier de 1 à 36 |
| `tsaromas`, `tswhiskyaromas` | Arômes | Liste de `{ "name", "hex" }`, 100 au maximum. `name` est obligatoire |
| `tsintensity` | Intensité visuelle | `tsintensity1` pâle, `tsintensity2` moyenne, `tsintensity3` intense |
| `tslimpidity` | Limpidité | `tslimpidity1` limpide, `tslimpidity2` voilé, `tslimpidity3` floue, `tslimpidity4` trouble |
| `tsshine` | Brillance | `tsshine1` terne, `tsshine2` mate, `tsshine3` brillant, `tsshine4` éclatant, `tsshine5` cristallin |
| `tsfluidity` | Fluidité | `tsfluidity1` visqueuse, `tsfluidity2` grasse, `tsfluidity3` épaisse, `tsfluidity4` coulante, `tsfluidity5` fluide |
| `tsfeeling` | Impression au nez | `tsfeeling1` défaut, `tsfeeling2` douteux, `tsfeeling3` simple, `tsfeeling4` franc, `tsfeeling5` complexe |
| `tsintensityv` | Intensité au nez | `tsintensityv1` fermé, `tsintensityv2` discret, `tsintensityv3` aromatique, `tsintensityv4` intense |
| `tsattaque` | Attaque | `tsattaque1` faible, `tsattaque2` ample, `tsattaque3` franche, `tsattaque4` puissante |
| `tssugar` | Sucre | `tssugar1` sec, `tssugar1b` demi-sec, `tssugar3` moelleux, `tssugar4` liquoreux, `tssugar2` doux (anciennes fiches) |
| `tsalcohol` | Alcool | `tsalcohol1` faible, `tsalcohol2` généreux, `tsalcohol3` gras, `tsalcohol4` échauffant |
| `tsacidity` | Acidité | `tsacidity1` molle, `tsacidity2` douce, `tsacidity3` fraîche, `tsacidity4` vive |
| `tstannin` | Tanins | `tstannin1` léger, `tstannin2` rêche, `tstannin3` corsé, `tstannin4` puissant |
| `tssalty` | Salinité | `tssalty1` absent, `tssalty2` iodé, `tssalty3` marin, `tssalty4` algal |
| `tspersistence` | Persistance | `tspersistence1` courte, `tspersistence2` moyenne, `tspersistence3` longue, `tspersistence4` durable |

PLOC peut proposer des limites plus basses, par exemple 25 °C pour `tsservice`, ou 24 pour `tscarafage` et `tscaudalie` sur Android. Une valeur plus haute s'affiche, mais peut être ramenée à cette limite si l'utilisateur la modifie.

Android a pu enregistrer ces choix dans la langue du téléphone. L'API les convertit en clés. Un texte qu'elle ne reconnaît pas est renvoyé tel quel.

### Document

`parent`, `type`, `contentType`, `size` en octets, `width`, `height`, `order`, `keywords`, `tags`.

- `parent` : `{ "type": "wine", "id": "w1", "name": "Château Exemple" }`. Ici, `type` est au singulier : `wine`, `rack`, `rackItem`, `tastingNote`, `order`, `document`, `country`, `region`, `appellation`, `classification`, `color`, `grape`, `bottleFormat`, `owner`, `vendor`.
- `type` : `word`, `excel`, `pdf`, `powerPoint`, `image`, `rtf`, `movie`, `html`, `text`, `sound`, `zip`, `folder`.

Le contenu n'est jamais dans la liste ni dans le détail. Pour l'obtenir :

```bash
curl -H "Authorization: Bearer $TOKEN" -o etiquette.jpg "$PLOUD/v2/cellar/documents/d1/content"
```

Les images JPEG, PNG, WebP, GIF et HEIC gardent leur type. Tout autre fichier, y compris SVG et HTML, est renvoyé en pièce jointe avec le type `application/octet-stream`.

### Propriétaire et vendeur

- **Liste :** `country`, `website`.
- **Détail :** en plus, `contact`, `email`, `phone`, `mobilePhone`, `fax`, `address1`, `address2`, `postalCode`, `city`, `location`, `comments`.

### Autres types

| Type | Champs en plus |
|---|---|
| `regions` | `country` |
| `appellations` | `region`, et `country` déduit de la région |
| `colors` | `hex`, par exemple `#c9193a`, et `ocValue`, la famille de couleur |
| `bottle-formats` | `volume` en litres |
| `countries`, `classifications`, `grapes` | Aucun |

## Écrire dans la cave

Il faut un token `write`. Tous les types peuvent être modifiés. Un [document](#ajouter-un-document) se crée et se supprime, mais ne se modifie pas.

| Route | Rôle |
|---|---|
| `POST /v2/cellar/{type}` | Crée un objet |
| `PATCH /v2/cellar/{type}/{id}` | Modifie les champs envoyés |
| `DELETE /v2/cellar/{type}/{id}` | Supprime un objet |
| `POST /v2/cellar/racks/{id}/duplicate` | Duplique un casier, sans ses vins |
| `POST /v2/cellar/tasting-note-templates` | Ajoute un [modèle de fiche](#modèles-de-fiche) de dégustation |
| `DELETE /v2/cellar/tasting-note-templates/{name}` | Supprime un modèle de fiche |
| `POST /v2/cellar/batch` | Applique plusieurs opérations, toutes ou aucune |
| `POST /v2/cellar/optimize` | [Réduit le fichier](#optimiser-le-fichier) de la cave |

Le corps est en JSON, avec l'en-tête `Content-Type: application/json` (ou en `multipart/form-data` pour [ajouter un document](#ajouter-un-document)), et ne dépasse pas 1 Mo, ou 29 Mo pour `POST /v2/cellar/documents` et `batch`. `DELETE` et `optimize` n'en ont pas.

### Créer

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{ "name": "Château Exemple", "vintage": 2018, "appellation": "2719" }' \
  "$PLOUD/v2/cellar/wines"
```

- `id` est facultatif : c'est un UUID, créé par le serveur si vous ne l'envoyez pas. Envoyez-le si vous voulez pouvoir réessayer sans risque : une seconde création avec le même `id` répond `identifier_used`.
- L'identifiant d'un objet supprimé n'est pas réutilisable.

### Modifier

```bash
curl -X PATCH -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{ "timestamp": 1717264800000, "note": 92, "comments": null }' \
  "$PLOUD/v2/cellar/wines/w1"
```

- `timestamp` est obligatoire : renvoyez celui que vous avez lu. Si l'objet a changé depuis, l'API répond `object_changed` et ne modifie rien. Relisez alors l'objet avant de recommencer.
- Un champ absent garde sa valeur. `null` l'efface, sauf pour `name`, `isFavorite`, `date`, `rows`, `columns`, `hex`, le `wine` d'une entrée ou d'une sortie, le `country` d'une région et la `region` d'une appellation. Pour `gridLabel`, `gridDirection`, `display`, `contentAlignment` et `ocValue`, `null` remet la valeur par défaut. C'est aussi vrai pour `from` et `to` dans `drinkPeriod`, `apogee` et `service`. `location` demande toujours `latitude` et `longitude`.

### Supprimer

```bash
curl -X DELETE -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/orders/o1?timestamp=1714566600000"
```

La suppression d'un vin est définitive. Elle supprime aussi ses entrées et sorties, ses notes de dégustation et ses documents. Ses emplacements restent dans les casiers, mais vides.

La suppression d'une note de dégustation supprime aussi ses documents.

La suppression d'un propriétaire ou d'un vendeur supprime aussi ses documents. Ses vins ou ses entrées et sorties sont conservés, mais leur `owner` ou leur `vendor` devient `null` : ils figurent aussi dans la réponse.

Pour les autres types, les vins sont toujours conservés :

| Suppression | Effet |
|---|---|
| Pays | Supprime aussi ses régions et leurs appellations. Efface `country`, `region` et `appellation` de ses vins, et `country` des propriétaires et des vendeurs |
| Région | Supprime aussi ses appellations. Efface `region` et `appellation` des vins, qui gardent leur pays |
| Appellation, couleur, classement, format de bouteille | Efface le lien des vins |
| Cépage | Ne change pas les vins : leur champ `grapes` est un texte |

Les documents des objets supprimés sont supprimés avec eux. Supprimer un pays du catalogue fourni par PLOC peut supprimer des centaines d'appellations : elles sont toutes dans `deleted`, et leurs identifiants ne sont pas réutilisables.

La suppression d'un document l'enlève aussi des vins et des notes de dégustation qui l'utilisent : leur `image` ou leur `coverImage` devient `null`, et ils figurent dans la réponse. S'il reste d'autres images à la note de dégustation, la première devient son `image`. Un vin suit la même règle, mais seulement s'il n'a plus ni `image` ni `coverImage`. C'est aussi le cas quand le document est supprimé avec son vin ou un autre objet. Supprimer un dossier supprime aussi les documents qu'il contient.

### Réponse

La réponse contient tous les objets modifiés ou supprimés, y compris le vin dont le stock a changé. `data` a le même format qu'en lecture ; il est abrégé ici. Une création répond avec le code 201. Si vos valeurs sont déjà celles de l'objet, rien n'est enregistré : `saved` est vide et le `timestamp` ne change pas.

```json
{
  "saved": [
    { "type": "order", "data": { "id": "0b0e7c1e-6f55-4a53-9d0f-2f4f6a6f2c11", "consumptions": 1, "timestamp": 1717351200000 } },
    { "type": "wine", "data": { "id": "w1", "bottles": 5, "timestamp": 1717351200000 } }
  ],
  "deleted": []
}
```

### Champs

Les champs ont le même nom qu'en lecture. Un lien vers un autre objet s'écrit avec son seul identifiant : `"country": "2584"`.

| Type | Champs modifiables |
|---|---|
| `wines` | `name` (obligatoire), `cuvee`, `vintage`, `country`, `region`, `appellation`, `classification`, `color`, `bottleFormat`, `owner`, `grapes`, `inventoryMode`, `isFavorite`, `note`, `estimatePrice`, `degree`, `drinkPeriod`, `apogee`, `service`, `meals`, `comments`, `tags`, `reference`, `language`, `location` |
| `orders` | `wine` (obligatoire, non modifiable ensuite), `purchases`, `consumptions`, `date`, `unitPrice`, `currency`, `occasion`, `vendor`, `comments` |
| `racks` | `name`, `rows`, `columns` (obligatoires), `model`, `comments`, `gridLabel`, `gridDirection`, `gridCustomNaming`, `intervals`, `populateRackItems`, `rackItems` (à la création seulement) : voir [Créer un casier](#créer-un-casier) |
| `rack-items` | `rack`, `row`, `column` (obligatoires, à la création seulement), `shape` (à la création seulement), `display`, `contentAlignment`, `tags`, `qrCode`, `wine` ; `moveTo` et `order` en modification : voir [Ranger et consommer](#ranger-et-consommer) |
| `tasting-notes` | `name`, `wine`, `date`, `note`, `vintage`, `mood`, `color`, `template` (à la création seulement), `fields`, `source`, `sourceName`, `language`, `location` : voir [Créer une note de dégustation](#créer-une-note-de-dégustation) |
| `owners`, `vendors` | `name` (obligatoire), `country`, `website`, `contact`, `email`, `phone`, `mobilePhone`, `fax`, `address1`, `address2`, `postalCode`, `city`, `location`, `comments` |
| `countries`, `classifications`, `grapes` | `name` (obligatoire) |
| `regions` | `name`, `country` (obligatoires) |
| `appellations` | `name`, `region` (obligatoires) |
| `colors` | `name`, `hex` (obligatoires), `ocValue` |
| `bottle-formats` | `name` (obligatoire), `volume` en litres, de 0 à 1 000 |
| `documents` | À la création seulement : `name`, `parent` (obligatoires), `content` ou `url`, `contentType`, `usage`, `keywords`, `tags` : voir [Ajouter un document](#ajouter-un-document) |

- **Texte :** 255 caractères au maximum ; 10 000 pour `comments`, `tags`, `keywords` et `grapes`, ainsi que les textes de `fields` dans une note de dégustation ; 10 pour `language`.
- **Coordonnées :** le format de `email`, `phone` et `website` n'est pas vérifié. Contrôlez `website` avant d'en faire un lien.
- **Provenance :** une appellation impose sa région, et une région impose son pays. Si vous changez seulement le pays, la région et l'appellation d'un autre pays sont effacées. Des valeurs contradictoires sont refusées.
- **Changement de pays ou de région :** si vous changez le pays d'une région, ses vins changent aussi de pays. Si vous changez la région d'une appellation, ses vins changent de région et de pays. Ils figurent dans la réponse.
- **Couleur :** `hex` s'écrit `#` suivi de 6 chiffres hexadécimaux. `ocValue` vaut `misc` par défaut.
- **Cépage :** renommer un cépage ne change pas le champ `grapes` des vins.
- **Stock :** `bottles` ne s'écrit pas. Pour ajouter ou retirer des bouteilles, créez une entrée (`purchases`) ou une sortie (`consumptions`). Le serveur recalcule le stock : entrées moins sorties, sans descendre sous le nombre de bouteilles rangées dans les casiers.
- **Date :** avec un fuseau horaire, par exemple `2024-06-01T10:00:00+02:00`. Sans `date`, une entrée, une sortie ou une note de dégustation est datée du moment de sa création.
- **Devise :** code ISO à 3 lettres majuscules.

### Créer un casier

Un casier se crée avec ses emplacements, de l'une de ces deux façons :

- `"populateRackItems": true` : le serveur crée un emplacement vide pour chaque case.
- `rackItems` : vous envoyez la liste des emplacements.

Il faut choisir l'une des deux, sinon l'API répond `invalid_parameter`.

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{ "name": "Mur", "rows": 6, "columns": 8, "populateRackItems": true }' \
  "$PLOUD/v2/cellar/racks"
```

Avec vos propres emplacements :

```json
{
  "name": "Étagère",
  "rows": 2,
  "columns": 2,
  "rackItems": [
    { "row": 0, "column": 0, "wine": "w1" },
    { "row": 0, "column": 1 }
  ]
}
```

- `rows` et `columns` vont de 1 à 50. Un casier existant plus grand garde sa taille, mais une dimension supérieure à 50 ne peut plus être augmentée.
- Chaque emplacement demande `row` et `column`, à partir de 0. Il accepte aussi `id`, `shape`, `display`, `contentAlignment`, `tags`, `qrCode` et `wine`. Deux emplacements ne peuvent pas avoir la même position.
- Pour l'instant, `shape` n'accepte que `round`. Les autres formes sont refusées à la création.
- `rackItems` peut ne pas couvrir toutes les cases, et les emplacements manquants peuvent être ajoutés plus tard.
- `wine` range une bouteille sans créer d'entrée. Le stock du vin n'augmente que s'il est inférieur au nombre de bouteilles rangées.
- Valeurs par défaut : `gridLabel` vaut `bothNumeric`, `gridDirection` `default`, `shape` `round`, `display` `default` et `contentAlignment` `middleCenter`.
- `x` et `y` de `gridCustomNaming` vont de 0 à 200.
- `intervals` accepte plusieurs espacements du même type, mais un seul par ligne ou par colonne. `value` doit se trouver dans la grille.
- La réponse contient le casier et tous ses emplacements, avec leurs identifiants.

### Modifier ou supprimer un casier

`PATCH /v2/cellar/racks/{id}` modifie les champs envoyés. `rackItems` n'y est pas accepté : chaque emplacement se modifie avec sa propre route.

- **Agrandir :** augmentez `rows` ou `columns`. Avec `"populateRackItems": true`, le serveur crée un emplacement vide pour chaque case qui n'en a pas. Sans lui, les nouvelles cases restent sans emplacement.
- **Réduire :** les emplacements hors de la nouvelle grille sont supprimés, ainsi que leurs `intervals` si vous ne les envoyez pas. Les lignes et les colonnes sont retirées à la fin.
- **Supprimer :** `DELETE /v2/cellar/racks/{id}` supprime aussi tous les emplacements du casier.

Les documents liés à un casier ou à un emplacement supprimé sont supprimés avec lui.

Pour ajouter un seul emplacement, utilisez `POST /v2/cellar/rack-items` avec `rack`, `row` et `column`. `DELETE /v2/cellar/rack-items/{id}` en supprime un.

Un emplacement qui contient une bouteille n'est jamais supprimé : l'API répond `slot_occupied` et ne change rien, même si un seul emplacement du casier est occupé. Déplacez, retirez ou consommez d'abord les bouteilles. Dans un [lot](#écrire-en-lot), vous pouvez vider les emplacements puis supprimer ou réduire le casier.

### Dupliquer un casier

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/racks/r1/duplicate"
```

La requête n'a pas de corps : s'il y en a un, il est ignoré. La copie reprend la grille, les étiquettes, les `intervals`, `model`, `comments` et l'aspect des emplacements. Les vins, les `tags` et les `qrCode` ne sont pas copiés.

La copie porte le nom du casier suivi d'un numéro, à partir de 2 : `Mur` donne `Mur #2`, puis `Mur #3`. Dupliquer `Mur #2` donne aussi le numéro suivant, et non `Mur #2 #2`. Un nom trop long est raccourci pour ne pas dépasser 255 caractères.

La réponse a le code 201 et contient le nouveau casier et ses emplacements. Chaque appel crée une copie : en cas de doute après une erreur réseau, relisez la liste des casiers avant de réessayer. La duplication n'est pas disponible dans un lot.

### Ranger et consommer

Les emplacements se modifient avec `PATCH /v2/cellar/rack-items/{id}`. Une case absente de `rack-items` ne peut pas recevoir de bouteille : créez d'abord son emplacement.

| Action | Champs |
|---|---|
| Ranger une bouteille | `"wine": "w1"` |
| Ranger une bouteille et créer l'achat | `"wine": "w1", "order": { "purchases": 6, "unitPrice": 14.5 }` |
| Déplacer la bouteille vers un autre emplacement | `"moveTo": "ri2"` |
| Retirer la bouteille sans la consommer | `"wine": null` |
| Consommer la bouteille et créer la sortie | `"wine": null, "order": { "occasion": "enjoy" }` |

Par exemple, pour consommer une bouteille :

```bash
curl -X PATCH -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{ "timestamp": 1717264800000, "wine": null, "order": { "occasion": "enjoy" } }' \
  "$PLOUD/v2/cellar/rack-items/ri1"
```

- `order` est facultatif. Il accepte les champs d'une entrée ou d'une sortie, sauf `wine`, qui est celui de l'emplacement. `purchases` (rangement) ou `consumptions` (sortie) vaut 1 par défaut : `"order": {}` suffit.
- `order` demande de ranger ou de retirer une bouteille dans la même requête. Si `wine` est absent ou ne change pas, l'API répond `invalid_parameter`.
- Avec `order`, le stock du vin est recalculé. Sans `order`, il ne change pas, sauf s'il devient inférieur au nombre de bouteilles rangées : il prend alors cette valeur. Une bouteille retirée sans `order` et sans achat enregistré disparaît donc du stock au prochain recalcul.
- L'emplacement d'arrivée doit être vide, sinon l'API répond `slot_occupied`. Il doit aussi se trouver dans les limites d'un casier existant.
- `moveTo` s'utilise seul, sans `wine` ni `order`. Le `timestamp` est celui de l'emplacement de départ.

### Créer une note de dégustation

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
      "tsnose": { "tsaromas": [{ "name": "cerise", "hex": "#c9193a" }] }
    }
  }' \
  "$PLOUD/v2/cellar/tasting-notes"
```

- `template` est le nom d'un [modèle](#modèles-de-fiche), `simple` par défaut. Il décide des champs de la fiche et ne se change plus ensuite. `whisky` se lit, mais ne permet pas encore de créer une note.
- `wine` est facultatif. S'il est présent, `name`, `vintage` et la famille de couleur viennent du vin si vous ne les envoyez pas. Sans `wine`, `name` est obligatoire.
- `source` vaut `me` par défaut.
- `note` va de 1 à 100.
- `color` accepte `hex` et `ocValue`, ensemble ou séparément. `#000000` est refusé, car PLOC ne sait pas distinguer le noir d'une couleur absente.
- `fields` utilise les noms de [Note de dégustation](#note-de-dégustation), en respectant les majuscules. Le modèle donne la section de chaque champ : `tscomments` est par exemple dans `introduction` avec `simple`, et dans `tsending` avec `expert`.
- `fields` se modifie champ par champ : ce que vous n'envoyez pas est conservé, et `null` efface un champ, une section ou toute la fiche. `tsaromas` est remplacé en entier.
- Un choix s'écrit avec sa clé ou avec son texte dans l'une des langues de PLOC : `"tstannin": "Corsé"` enregistre `tstannin3`. Les majuscules ne comptent pas, sauf pour les choix d'un champ personnalisé. Dans un programme, préférez la clé : le texte peut changer. Les sections et les champs s'écrivent toujours avec leur clé, ou leur nom s'ils n'en ont pas.
- Une section ou un champ absent de la fiche est refusé avec `unknown_parameter`, et un choix absent de la liste avec `invalid_parameter`. Un nombre ou un choix déjà enregistré par PLOC est toujours accepté si vous le renvoyez tel quel.
- Si `fields` vaut `null` en lecture, les champs disponibles sont ceux du modèle de la note, ou de `simple` si PLOUD ne connaît pas ce modèle.
- `image` ne se modifie pas directement : [ajoutez](#ajouter-un-document) ou supprimez un document.

### Modèles de fiche

Un modèle donne la liste des champs d'une fiche de dégustation, dans l'ordre d'affichage. PLOUD fournit `simple` et `expert`. Vous pouvez ajouter les vôtres : ils ne concernent que votre compte.

| Route | Rôle |
|---|---|
| `GET /v2/cellar/tasting-note-templates` | Tous les modèles, dans `items` |
| `GET /v2/cellar/tasting-note-templates/{name}` | Un modèle |
| `POST /v2/cellar/tasting-note-templates` | Ajoute un modèle |
| `DELETE /v2/cellar/tasting-note-templates/{name}` | Supprime un modèle ajouté |

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{
    "name": "rapide",
    "fields": [
      {
        "t": 1,
        "f": [
          { "t": 65552, "l": "tsdate", "m": "\ue9f2" },
          { "t": 67586, "l": "tsplace", "m": "\ue900" },
          { "t": 2, "n": "Verre INAO", "m": "\ue95a" }
        ]
      },
      {
        "t": 1, "n": "Accords",
        "f": [{ "t": 64, "n": "Fromage", "o": [{ "n": "Comté" }, { "n": "Brie" }] }]
      }
    ]
  }' \
  "$PLOUD/v2/cellar/tasting-note-templates"
```

- `name` : 50 caractères au maximum, en minuscules sans accent, chiffres et tirets. C'est le nom du fichier JSON créé à côté de la cave, ici `rapide.json`.
- `fields` est au format des fiches de PLOC : une liste de sections, chacune avec au moins un champ. Le fichier JSON contient exactement cette liste. Pour partir d'un modèle existant, lisez `simple` ou `expert` et modifiez leur `fields`.

| Propriété | Sens |
|---|---|
| `t` | Type, obligatoire. Section : `1`, ou `262145` avec un raccourci dans PLOC. Champ personnalisé : `2` pour un texte, `64` pour une liste de choix ; ajoutez `131072` pour un champ privé |
| `l` | Clé PLOC, par exemple `tsplace` |
| `n` | Nom d'un élément sans clé |
| `m` | Icône, facultative |
| `i` | Identifiant numérique, facultatif |
| `f` | Champs d'une section |
| `o` | Choix d'une liste, avec `n` ou `l`, et `h` pour une couleur. Un choix vide est ajouté au début s'il n'y en a pas |

- Un champ avec une clé garde le type de PLOC : copiez-le depuis `expert`. Ses choix sont ceux de PLOC pour ce champ, avec leur clé. `tsintensity` accepte deux couleurs (`h`) au maximum.
- Les champs `tsdate` et `tsplace` sont obligatoires.
- Une clé ne figure qu'une fois dans le modèle. Un nom ne figure qu'une fois dans sa section, sans tenir compte des majuscules, et ne peut pas être une clé PLOC. Deux sections ne peuvent pas porter le même nom.
- Un modèle ne contient pas de valeur (`v`). Il a 100 champs au maximum, et 100 choix par liste.
- En lecture, `translations` donne le texte des sections, des champs et de tous leurs choix : voir [Textes des fiches](#textes-des-fiches).
- `isBuiltIn` vaut `true` pour un modèle fourni par PLOUD. Il ne peut pas être supprimé.
- Un modèle ne se modifie pas : supprimez-le, puis ajoutez-le à nouveau. Chaque note garde ses propres champs : elle ne change pas et reste modifiable, même si son modèle est supprimé.
- Un compte peut ajouter 100 modèles au maximum.
- Les modèles servent à l'API. Ils ne sont pas envoyés aux appareils et ne s'écrivent pas dans un lot. Les notes créées avec eux se synchronisent normalement.
- La réponse a le même format que les autres [écritures](#réponse), avec le type `tastingNoteTemplate`.

### Ajouter un document

Un document est lié à un vin ou à une note de dégustation. Envoyez son fichier tel quel, en `multipart/form-data`, avec les autres champs en JSON dans `data` :

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" \
  -F 'data={ "name": "Étiquette", "parent": { "type": "wine", "id": "w1" }, "usage": "image" }' \
  -F 'file=@etiquette.jpg' \
  "$PLOUD/v2/cellar/documents"
```

Le corps peut aussi être en JSON, avec le fichier en base64 dans `content`. C'est environ un tiers plus lourd, mais c'est le seul moyen d'envoyer un fichier dans un [lot](#écrire-en-lot) :

```json
{
  "name": "Étiquette",
  "parent": { "type": "wine", "id": "w1" },
  "content": "/9j/4AAQSkZJRgABAQ..."
}
```

Ou donnez son adresse dans `url`, et PLOUD le télécharge :

```json
{
  "name": "Étiquette",
  "parent": { "type": "tastingNote", "id": "t1" },
  "url": "https://example.com/etiquette.jpg"
}
```

- `parent.type` vaut `wine` ou `tastingNote`.
- La première image ajoutée à une note de dégustation en devient l'`image`, même sans `usage`. Un vin n'utilise une image que si `usage` le demande.
- `name` est un nom de fichier, comme dans les apps. S'il n'a pas l'extension du fichier, le serveur l'ajoute : `Étiquette` devient `Étiquette.jpg`. Sans elle, les apps ne pourraient pas ouvrir un PDF, par exemple. Il remplace aussi par `-` les tabulations, les retours à la ligne et les caractères `/ \ : * ? " < > |`, enlève les points et les espaces au début et à la fin, et raccourcit un nom de plus de 240 octets. La réponse contient le nom enregistré.
- `usage` est facultatif. `image` fait du document l'image du vin ou de la note, `coverImage` l'image de couverture du vin. Un document ne peut pas être les deux à la fois. Il faut un fichier image. L'ancienne image n'est plus utilisée, mais son document est conservé.
- Donnez un seul fichier : `file`, `content` ou `url`.
- Les fichiers d'une requête ne dépassent pas 20 Mo au total, téléchargements compris, même dans un lot. Au-delà, l'API répond `document_too_large`.
- Les images JPEG, PNG, WebP, GIF et HEIC et les PDF sont reconnus d'après leur contenu.
- Une image de plus de 1 024 px de côté est réduite à cette taille, comme dans les apps, et enregistrée en JPEG. Une image HEIC est toujours convertie en JPEG, et une photo tournée est redressée. Une image animée réduite ne garde que sa première image. Les autres images restent telles quelles, avec les informations de la photo, comme sa position GPS. `contentType`, `size`, `width`, `height` et l'extension du nom sont ceux de l'image enregistrée.
- Une image de plus de 60 millions de pixels, ou trop lourde à convertir, est refusée avec `document_too_large`, et une image à convertir mais illisible avec `invalid_parameter`.
- Pour un autre fichier, indiquez `contentType`. Il est facultatif si le bon type est déjà donné par le site de `url` ou par l'en-tête `Content-Type` de la partie `file`.

| `type` obtenu | `contentType` accepté |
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

Tout autre fichier est refusé avec `invalid_parameter` sur `contentType`.

`url` accepte `http` et `https`, sans identifiants dans l'adresse. PLOUD suit 5 redirections au maximum et refuse les adresses privées ainsi que celles du réseau IPv6 du serveur. Avec Docker, ce réseau IPv6 n'est pas toujours visible du conteneur. Tous les téléchargements d'une requête doivent se terminer en 30 secondes. En cas d'échec, l'API répond `download_failed` et rien n'est enregistré.

Dans un lot, tous les fichiers sont lus et téléchargés avant la première opération. Une erreur sur un fichier est donc signalée avant celle d'une opération précédente.

Si un proxy inverse est placé devant PLOUD, il doit accepter des corps de 29 Mo.

Un document ne se modifie pas : `PATCH` répond `type_not_editable`. Pour le remplacer, supprimez-le et créez-en un autre, par exemple dans un même lot.

### Écrire en lot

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

- `action` vaut `create`, `update` ou `delete`. Ici, `type` est au singulier : `wine`, `order`, `rack`, `rackItem`, `tastingNote`, `owner`, `vendor`, `country`, `region`, `appellation`, `color`, `grape`, `classification`, `bottleFormat` ou `document` (sans `update`).
- Pour une création, `id` se place à côté de `action`, pas dans `data`.
- Un lot contient de 1 à 200 opérations, appliquées dans l'ordre. Un même objet n'y figure qu'une fois : un emplacement ne peut donc pas être vidé puis rempli par deux opérations sur son `id`.
- Un lot peut créer 10 000 emplacements au maximum, tous casiers confondus.
- Un emplacement d'arrivée (`moveTo`) ne compte pas comme une opération sur cet emplacement. Pour le modifier ensuite dans le même lot, envoyez le `timestamp` lu avant le lot.
- Il en va de même pour tout objet modifié par une autre opération, par exemple les vins d'un propriétaire supprimé ou d'une région qui change de pays.
- Un objet supprimé avec un autre, par exemple une région avec son pays, n'existe plus pour les opérations suivantes : l'API répond `object_not_found`.
- Une opération peut utiliser un objet créé plus tôt dans le lot, si vous avez choisi son `id`. Pour modifier un emplacement créé avec son casier dans le même lot, envoyez `"timestamp": 0`.
- À la première erreur, rien n'est enregistré. `operation` donne le numéro de l'opération en cause, à partir de 0 :

```json
{ "status": "error", "error": "invalid_parameter", "parameter": "data.wine", "operation": 1 }
```

### Synchronisation

PLOUD prévient PLOC 5 secondes après la dernière écriture, et au plus tard 30 secondes après la première. Les appareils se synchronisent alors. Si PLOC ne répond pas, l'écriture reste enregistrée et les appareils la reçoivent à leur prochaine synchronisation.

Si un appareil a modifié le même objet hors connexion, sa version remplace celle de l'API lors de sa synchronisation.

### Optimiser le fichier

Le fichier de la cave garde sa taille après une suppression : l'espace libéré sert aux prochains ajouts. Cette route rend cet espace au disque, par exemple après avoir supprimé des vins avec leurs photos.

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

- `before` et `after` sont en octets. `gain` est la part de la taille de départ qui a été libérée, en %.
- `text` résume ces valeurs pour la lecture, toujours en anglais (1 MB = 1 000 000 octets). Pour un calcul ou un affichage traduit, partez des nombres.
- Si moins de 10 % du fichier est récupérable, rien n'est fait : les deux tailles sont identiques, `gain` vaut 0 et `text` se termine par `(unchanged)`.
- À chaque appel, PLOUD vérifie d'abord l'intégrité du fichier, même s'il n'y a rien à récupérer. S'il est abîmé, rien n'est modifié ni réparé : l'API répond `cellar_corrupted` et le détail est dans les journaux du serveur. `count` donne le nombre de problèmes trouvés, à titre indicatif et 100 au maximum :

```json
{ "status": "error", "error": "cellar_corrupted", "count": 3 }
```

- Le contenu de la cave, les `timestamp` et `timeLastModified` ne changent pas. Les appareils n'ont rien à synchroniser. Seul le `size` du [résumé](#résumé) change.
- Le serveur a besoin temporairement d'un espace disque libre pouvant atteindre deux fois la taille du fichier, dont une partie dans son dossier temporaire (celui du conteneur avec Docker). S'il en manque, l'API répond `cellar_unavailable` et le fichier reste intact.
- Pendant l'optimisation, les autres requêtes peuvent attendre ou répondre `cellar_unavailable`.

## Traductions

Les réponses de la cave contiennent des noms stables, comme `beurk` ou `redMeat`, quelle que soit la langue. Cette route donne les textes à afficher. Elle ne demande pas de token.

```bash
curl "$PLOUD/v2/translations?language=fr"
```

```json
{
  "language": "fr",
  "translations": {
    "order.occasion.beurk": "Beurk",
    "wine.meals.redMeat": "viandes rouges",
    "tslimpidity1": "Limpide",
    "tslimpidity": "Limpidité"
  }
}
```

La langue se choisit comme indiqué dans [Langue](#langue).

| Clé | Texte |
|---|---|
| `order.occasion.{valeur}` | Valeurs de `occasion` d'une commande |
| `wine.meals.{valeur}` | Valeurs de `meals` d'un vin |
| Autres clés | Clés de PLOC, inchangées, par exemple `tslimpidity` pour « Limpidité » et `tslimpidity1` pour « Limpide » |

### Langue

La langue est la première trouvée parmi :

1. le paramètre `language`, par exemple `?language=fr`. Une langue non prise en charge donne `invalid_parameter` ;
2. l'en-tête `x-ploc-language`, par exemple `x-ploc-language: fr`. `fr-CA` et `fr_CA` donnent `fr`. Une langue non prise en charge est ignorée ;
3. l'en-tête `Accept-Language` ;
4. l'anglais.

`GET /v2/translations/languages` donne les langues prises en charge. Elle ne demande pas de token et n'accepte aucun paramètre.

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

### Textes des fiches

Les réponses qui contiennent des fiches de dégustation donnent aussi le texte de leurs clés, dans `translations`, à la racine :

```json
{
  "fields": { "tsvisual": { "tslimpidity": "tslimpidity1" } },
  "translations": {
    "tsdate": "Date de la dégustation",
    "tscolor": "Couleur du vin",
    "tsvisual": "Visuel",
    "tslimpidity": "Limpidité",
    "tslimpidity1": "Limpide"
  }
}
```

- Routes : `/v2/cellar`, `/v2/cellar/tasting-notes`, `/v2/cellar/tasting-notes/{id}`, `/v2/cellar/wines/{id}`, `/v2/cellar/wines` avec `include=tastingNotes`, `/v2/cellar/tasting-note-templates` et `/v2/cellar/tasting-note-templates/{name}`. Elles acceptent `language` et `x-ploc-language`.
- `translations` ne contient que les clés de la réponse, avec toujours `tsdate` et `tscolor`. Dans une liste, il est commun à toute la page.
- Un nom personnalisé, comme `Verre INAO`, n'y figure pas : affichez-le tel quel.
- `translations` est vide si PLOUD a été compilé sans les textes.
- Les réponses des écritures ne le contiennent pas.

### Télécharger les textes

Les textes sont intégrés aux versions publiées de PLOUD. Si vous compilez PLOUD vous-même, téléchargez-les avant chaque compilation, à la racine de ce dépôt. Sans eux, la route répond `translations_not_found`.

```bash
dotnet run scripts/sync-translations.cs
```

Avec Docker sous Linux ou sur un Mac, sans le SDK .NET :

```bash
docker run --rm --user "$(id -u):$(id -g)" -e HOME=/tmp -v "$PWD":/src -w /src mcr.microsoft.com/dotnet/sdk:10.0 dotnet run scripts/sync-translations.cs
```

Recompilez ensuite PLOUD. Si le téléchargement échoue ou est incomplet, les textes déjà présents sont conservés.

Sur un NAS Synology, lancez la commande Docker en SSH, avec `sudo` devant `docker`.

## Erreurs

```json
{ "status": "error", "error": "invalid_parameter", "parameter": "pageSize" }
```

- `error` n'est présent que si le serveur peut préciser la cause.
- `parameter` n'est présent que pour les erreurs 400. Il donne le nom du paramètre ou du champ en cause.
- `operation` n'est présent que pour une erreur dans un [lot](#écrire-en-lot).
- `count` n'est présent que pour `cellar_corrupted`.

| Code | `error` | Cause |
|---|---|---|
| 400 | `unknown_parameter` | Paramètre inconnu, ou non accepté par ce type |
| 400 | `invalid_parameter` | Valeur refusée, champ obligatoire absent ou paramètre répété |
| 400 | `download_failed` | Le fichier de `url` n'a pas pu être téléchargé |
| 400 | `invalid_body` | Corps absent, JSON ou `multipart/form-data` incorrect |
| 401 | | Token absent, expiré ou refusé |
| 403 | | Droit insuffisant, ou PLOC refuse de prolonger ou de révoquer le token |
| 404 | `unknown_type` | Type inconnu |
| 404 | `object_not_found` | Objet introuvable |
| 404 | `template_not_found` | [Modèle de fiche](#modèles-de-fiche) introuvable |
| 404 | `content_not_found` | Document sans contenu |
| 404 | `cellar_not_found` | Aucune cave sur ce serveur pour ce compte |
| 404 | `translations_not_found` | Textes absents de cette version de PLOUD |
| 404 | `api_disabled` | API v2 [désactivée](configuration.md#réglages) sur ce serveur : `/version` renvoie alors `"api": false` dans `features` |
| 404 | | Adresse inconnue |
| 405 | `type_not_editable` | Un document ne se modifie pas : supprimez-le et créez-en un autre |
| 405 | | Méthode non acceptée |
| 409 | `object_changed` | Objet modifié depuis votre lecture : relisez-le |
| 409 | `identifier_used` | Identifiant déjà utilisé, y compris par un objet supprimé |
| 409 | `slot_occupied` | L'emplacement contient une bouteille : il ne peut ni en recevoir une autre, ni être supprimé |
| 409 | `template_exists` | Un modèle de fiche porte déjà ce nom |
| 409 | `template_read_only` | Modèle fourni par PLOUD : il ne peut pas être supprimé |
| 409 | `too_many_templates` | Le compte a déjà 100 modèles de fiche |
| 413 | `body_too_large` | Corps de plus de 1 Mo, ou de plus de 29 Mo pour `documents` et `batch` |
| 413 | `document_too_large` | Plus de 20 Mo de fichiers dans la requête, ou une image trop grande |
| 415 | `invalid_body` | En-tête `Content-Type` absent ou différent de `application/json` (`multipart/form-data` n'est accepté que par `POST /v2/cellar/documents`) |
| 500 | `cellar_corrupted` | Fichier de la cave abîmé, détecté par [`optimize`](#optimiser-le-fichier) : réessayer ne sert à rien, consultez les journaux du serveur |
| 503 | `cellar_unavailable` | Cave verrouillée ou illisible : réessayez plus tard. Si l'erreur persiste, consultez les journaux du serveur. |
| 503 | | Autorisation momentanément impossible : réessayez plus tard |

Les noms de paramètres respectent les majuscules : `pageSize`, pas `pagesize`.

## Confidentialité

Les réponses ne doivent pas être mises en cache (`Cache-Control: no-store`), sauf le fichier du SDK. PLOUD n'écrit pas le texte recherché dans ses journaux avec les réglages fournis. Votre serveur web ou votre proxy peut en revanche enregistrer l'adresse complète des requêtes, `q` compris : c'est souvent le cas d'IIS. Désactivez l'enregistrement de la chaîne de requête si vous voulez l'éviter.
