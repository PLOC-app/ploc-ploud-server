# API v2

L'API v2 permet de lire une cave depuis un client web, un script ou un assistant. Elle est en **lecture seule** et renvoie du JSON.

Les exemples utilisent un serveur et un token fictifs :

```bash
PLOUD="https://ploud.example.com"
TOKEN="token-fictif"
```

## Authentification

Envoyez votre token PLOUD dans l'en-tête `Authorization` de chaque requête, sauf pour les [traductions](#traductions). Il n'est accepté nulle part ailleurs, ni dans l'adresse ni dans un cookie.

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar"
```

- Un token donne accès à une seule cave, celle de son compte.
- Un token `read` ou `write` permet de lire.

| Route | Rôle |
|---|---|
| `GET /v2/token` | Droit du token (`access`) et date d'expiration (`expires`) |
| `POST /v2/token/renew` | Prolonge le token |
| `POST /v2/token/revoke` | Révoque le token |

## Routes de la cave

| Route | Réponse |
|---|---|
| `GET /v2/cellar` | Résumé : nombre d'objets de chaque type, derniers vins et dernières dégustations |
| `GET /v2/cellar/{type}` | Une page d'objets |
| `GET /v2/cellar/{type}/{id}` | Un objet |
| `GET /v2/cellar/documents/{id}/content` | Le fichier d'un document |

Les types s'écrivent toujours au pluriel et en minuscules :

| Type | Contenu | Filtres | `q` | Ordre |
|---|---|---|---|---|
| `wines` | Vins | `country`, `region`, `appellation`, `color`, `vintage`, `isFavorite`, `inStock` | Oui | Nom |
| `racks` | Casiers | | Oui | Nom |
| `rack-items` | Emplacements des casiers | `rack`, `wine` | Non | Identifiant du casier, ligne, colonne |
| `tasting-notes` | Notes de dégustation | `wine` | Oui | Date, la plus récente d'abord |
| `orders` | Entrées et sorties de bouteilles | `wine` | Non | Date, la plus récente d'abord |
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
  "latestWines": [
    { "id": "w1", "name": "Château Exemple", "vintage": 2018, "timeCreated": "2024-05-01T12:30:00Z" }
  ],
  "latestTastingNotes": [
    {
      "id": "t1",
      "name": "Première note",
      "vintage": 2018,
      "date": "2024-06-01T18:00:00Z",
      "note": 92,
      "wine": { "id": "w1", "name": "Château Exemple" }
    }
  ]
}
```

- `currency` : devise choisie dans PLOC (code ISO à 3 lettres). C'est aussi celle de `estimatePrice`. Si aucune n'a été choisie, l'API renvoie `EUR`, alors que PLOC utilise la devise de l'appareil.
- `timeLastModified` : dernière modification de la cave sur le serveur. Si cette date n'a pas changé, inutile de tout relire.
- `size` : taille du fichier de la cave sur le serveur, en octets.
- `counts` : `wines` compte les fiches de vin, `bottles` additionne leurs bouteilles.
- `latestWines` : les 5 dernières fiches de vin créées.
- `latestTastingNotes` : les 5 dégustations les plus récentes, selon leur date. `vintage` est le millésime dégusté.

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
| `country`, `region`, `appellation`, `color`, `rack`, `wine`, `parent` | Identifiant de l'objet |
| `vintage` | Année, de 1 à 9999 |
| `isFavorite` | `true` ou `false` |
| `inStock` | `true` : au moins une bouteille ; `false` : aucune |

Les vins rouges en stock d'une région, par exemple :

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/wines?region=2686&color=8024&inStock=true"
```

Utilisez toujours l'identifiant, pas le nom. Pour le trouver, cherchez l'objet avec `q`. Un identifiant inconnu donne une liste vide.

## Recherche

`q` cherche dans le nom, et aussi dans la cuvée pour les vins.

```bash
curl -G -H "Authorization: Bearer $TOKEN" --data-urlencode "q=chateau margaux" "$PLOUD/v2/cellar/wines"
```

- Les accents et les majuscules ne comptent pas.
- Tous les mots doivent être présents, dans n'importe quel ordre.
- Le texte doit contenir de 2 à 100 caractères.

## Format des réponses

- **Valeur absente :** `null`. Une note, un millésime, un prix, un degré ou une température à 0 dans l'application est considéré comme non renseigné.
- **Dates :** ISO 8601 en UTC, par exemple `2024-05-01T12:30:00Z`.
- **Référence :** `{ "id": "2584", "name": "France" }`. `name` vaut `null` si l'objet a été supprimé.
- **Texte prédéfini :** une valeur inconnue du serveur donne `null`.

Tous les objets ont `id`, `name`, `timeCreated` et `timeLastModified`.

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
      "comments": null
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
  "timeLastModified": "2024-06-01T18:00:00Z"
}
```

- `rackItems`, `orders`, `tastingNotes` et `documents` sont toujours présents dans le détail d'un vin. Dans une liste, demandez-les avec `include` :

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/wines?inStock=true&include=rackItems,orders,tastingNotes,documents"
```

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

`wine`, `date`, `note`, `vintage`, `mood`, `color`, `comments`, `place`, `people`, `meals`, `template`, `sheet`, `source`, `sourceName`, `language`, `location`, `image`.

- `comments`, `place`, `people` et `meals` : commentaire, lieu, personnes présentes et plats, en texte libre. Plusieurs valeurs sont séparées par des virgules. PLOC considère `people` comme un champ privé : évitez de l'afficher publiquement.
- `mood` : `nasty`, `blah`, `angry`, `banal`, `surprised`, `happy`, `love`.
- `source` : `me`, `professional`, `winery`, `plocr` (un utilisateur de PLOC), `paid`.
- `color` : couleur observée, par exemple `{ "r": 128, "g": 0, "b": 0, "hex": "#800000", "ocValue": "red" }`. `r`, `g`, `b` et `hex` valent `null` si aucune couleur n'a été choisie.
- `ocValue` : famille de couleur du vin, `red`, `white`, `rose`, `champagne`, `misc` ou `sweet`. `red` peut aussi vouloir dire que la famille n'a pas été enregistrée.
- `template` : modèle de fiche, `simple`, `expert` ou `whisky`.
- `sheet` : fiche de dégustation détaillée, ou `null` si rien n'est rempli.

```json
{
  "decanting": 2,
  "serviceTemperature": 17,
  "whiskyType": null,
  "visual": { "intensity": "deep", "limpidity": "clear", "brightness": "bright", "fluidity": "flowing" },
  "nose": {
    "impression": "complex",
    "intensity": "aromatic",
    "aromas": [{ "name": "cerise", "hex": "#c9193a" }]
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

`decanting` est en heures, `serviceTemperature` en °C et `caudalies` en secondes. `visual`, `nose` et `mouth` valent `null` si la partie est vide. `aromas` contient du texte libre, dans la langue de l'utilisateur.

| Champ | Valeurs |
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

Android enregistre ces valeurs dans la langue du téléphone. L'API les convertit. Un texte qu'elle ne reconnaît pas est renvoyé tel quel.

### Document

`parent`, `type`, `contentType`, `size` en octets, `width`, `height`, `order`, `keywords`, `tags`.

- `parent` : `{ "type": "wine", "id": "w1", "name": "Château Exemple" }`. Ici, `type` est au singulier : `wine`, `rack`, `rack-item`, `tasting-note`, `order`, `document`, `country`, `region`, `appellation`, `classification`, `color`, `grape`, `bottle-format`, `owner`, `vendor`.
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
    "tastingNotes.visual.limpidity.clear": "Limpide",
    "tslimpidity": "Limpidité"
  }
}
```

- `language` : `fr`, `en`, `es`, `de`, `it` ou `pt`. Sans ce paramètre, la langue vient de l'en-tête `Accept-Language`, puis l'anglais est utilisé.

| Clé | Texte |
|---|---|
| `order.occasion.{valeur}` | Valeurs de `occasion` d'une commande |
| `wine.meals.{valeur}` | Valeurs de `meals` d'un vin |
| `tastingNotes.{champ}.{valeur}` | Valeurs de la fiche de dégustation, par exemple `tastingNotes.mouth.sugar.dry` |
| Autres clés | Clés de PLOC, inchangées, par exemple `tslimpidity` pour le titre « Limpidité » |

Les textes sont intégrés aux versions publiées de PLOUD. Si vous compilez PLOUD vous-même, ils sont absents et la route répond `translations_not_found`.

## Erreurs

```json
{ "status": "error", "error": "invalid_parameter", "parameter": "pageSize" }
```

- `error` n'est présent que si le serveur peut préciser la cause.
- `parameter` n'est présent que pour les erreurs 400. Il donne le nom du paramètre en cause.

| Code | `error` | Cause |
|---|---|---|
| 400 | `unknown_parameter` | Paramètre inconnu, ou non accepté par ce type |
| 400 | `invalid_parameter` | Valeur refusée ou paramètre répété |
| 401 | | Token absent, expiré ou refusé |
| 403 | | Droit insuffisant |
| 404 | `unknown_type` | Type inconnu |
| 404 | `object_not_found` | Objet introuvable |
| 404 | `content_not_found` | Document sans contenu |
| 404 | `cellar_not_found` | Aucune cave sur ce serveur pour ce compte |
| 404 | `translations_not_found` | Textes absents de cette version de PLOUD |
| 404 | | Adresse inconnue, ou API v2 [désactivée](configuration.md#réglages) sur ce serveur : `/version` renvoie alors `"api": false` dans `features` |
| 405 | | Méthode non acceptée |
| 503 | `cellar_unavailable` | Cave verrouillée ou illisible : réessayez plus tard. Si l'erreur persiste, consultez les journaux du serveur. |
| 503 | | Autorisation momentanément impossible : réessayez plus tard |

Les noms de paramètres respectent les majuscules : `pageSize`, pas `pagesize`.

## Confidentialité

Les réponses ne doivent pas être mises en cache (`Cache-Control: no-store`). PLOUD n'écrit pas le texte recherché dans ses journaux avec les réglages fournis. Votre serveur web ou votre proxy peut en revanche enregistrer l'adresse complète des requêtes, `q` compris : c'est souvent le cas d'IIS. Désactivez l'enregistrement de la chaîne de requête si vous voulez l'éviter.
