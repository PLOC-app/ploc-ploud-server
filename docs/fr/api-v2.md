# API v2

L'API v2 permet de lire une cave depuis un client web, un script ou un assistant. Elle est en **lecture seule** et renvoie du JSON.

Les exemples utilisent un serveur et un token fictifs :

```bash
PLOUD="https://ploud.example.com"
TOKEN="token-fictif"
```

## Authentification

Envoyez votre token PLOUD dans l'en-tête `Authorization` de chaque requête. Il n'est accepté nulle part ailleurs, ni dans l'adresse ni dans un cookie.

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
| `GET /v2/cellar` | Résumé : `wines`, `racks`, `tastingNotes`, et `fileSize` en octets |
| `GET /v2/cellar/{type}` | Une page d'objets |
| `GET /v2/cellar/{type}/{id}` | Un objet |
| `GET /v2/cellar/documents/{id}/content` | Le fichier d'un document |

Les types sont toujours au pluriel :

| Type | Contenu | Filtres | `q` | Ordre |
|---|---|---|---|---|
| `wines` | Vins | `country`, `region`, `appellation`, `color`, `vintage`, `favorite`, `inStock` | Oui | Nom |
| `racks` | Casiers | | Oui | Nom |
| `rack-items` | Emplacements des casiers | `rack`, `wine` | Non | Casier, ligne, colonne |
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
| `favorite` | `true` ou `false` |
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

Tous les objets ont `id`, `name`, `createdAt` et `updatedAt`.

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
  "language": "fr",
  "location": null,
  "image": { "id": "d1", "width": 800, "height": 600 },
  "coverImage": null,
  "rackItems": [
    { "id": "ri1", "rack": { "id": "r1", "name": "Mur" }, "row": 2, "column": 5 }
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
      "vendor": { "id": "v1", "name": "Caviste" }
    }
  ],
  "tastingNotes": [
    { "id": "t1", "name": "Première note", "date": "2024-06-01T18:00:00Z", "note": 92 }
  ],
  "createdAt": "2024-05-01T12:30:00Z",
  "updatedAt": "2024-06-01T18:00:00Z"
}
```

- `rackItems`, `orders` et `tastingNotes` sont toujours présents dans le détail d'un vin. Dans une liste, demandez-les avec `include` :

```bash
curl -H "Authorization: Bearer $TOKEN" "$PLOUD/v2/cellar/wines?inStock=true&include=rackItems,orders,tastingNotes"
```

- `note` va de 1 à 100.
- `inventoryMode` : `automatic` ou `manual`.
- `grapes` : un cépage seul sans pourcentage vaut 100. S'il y en a plusieurs, un pourcentage non précisé vaut `null`.
- `meals` : `aperitif`, `soup`, `starter`, `charcuterie`, `seafood`, `fish`, `whiteMeat`, `game`, `poultry`, `redMeat`, `dishesAndVegetables`, `cheese`, `dessert`.
- `image` et `coverImage` : `id` est l'identifiant d'un document.

### Casier et emplacement

- **Casier :** `model`, `rows`, `columns`, `legend`, `naming`, `rowLabelOffset`, `columnLabelOffset`, `intervals`, `comments`.
- **Emplacement :** `rack`, `wine`, `row`, `column`, `shape`, `display`, `alignment`, `tags`, `qrCode`. `wine` vaut `null` si l'emplacement est vide.

`row` et `column` commencent à **0**, contrairement à `page`. L'étiquette affichée dans PLOC dépend du casier :

- `legend` : `none`, `letters`, `numbers`, `columnLettersRowNumbers` ou `columnNumbersRowLetters`.
- `naming` : `default`, `reverseColumns`, `reverseRows` ou `reverseBoth`. Un axe inversé se compte depuis la fin.
- `rowLabelOffset` et `columnLabelOffset` décalent la première étiquette.

### Commande

`wine`, `vendor`, `date`, `purchased`, `consumed`, `unitPrice`, `currency`, `occasion`, `comments`, `productUrl`.

`occasion` : `enjoy`, `party`, `gift`, `sale`, `lost`, `vinDredi`, `because`, `inventory`, `lockdown`.

### Note de dégustation

`wine`, `date`, `note`, `vintage`, `mood`, `color`, `source`, `sourceName`, `language`, `location`, `image`.

- `mood` : `nasty`, `blah`, `angry`, `banal`, `surprised`, `happy`, `superStar`.
- `source` : `me`, `professional`, `winery`, `plocr`, `paid`.
- `color` : couleur observée, par exemple `#800000`.

### Document

`parent`, `type`, `contentType`, `size` en octets, `width`, `height`, `order`, `keywords`, `tags`.

- `parent` : `{ "type": "wine", "id": "w1", "name": "Château Exemple" }`. Ici, `type` est au singulier.
- `type` : `word`, `excel`, `pdf`, `powerPoint`, `image`, `rtf`, `movie`, `html`, `text`, `sound`, `zip`, `folder`.

Le contenu n'est jamais dans la liste ni dans le détail. Pour l'obtenir :

```bash
curl -H "Authorization: Bearer $TOKEN" -o etiquette.jpg "$PLOUD/v2/cellar/documents/d1/content"
```

Les images JPEG, PNG, WebP, GIF et HEIC gardent leur type. Tout autre fichier, y compris SVG et HTML, est renvoyé en pièce jointe avec le type `application/octet-stream`.

### Propriétaire et vendeur

- **Liste :** `country`, `website`.
- **Détail :** en plus, `contactName`, `email`, `phone`, `mobile`, `fax`, `address1`, `address2`, `postalCode`, `city`, `location`, `comments`.

### Autres types

| Type | Champs en plus |
|---|---|
| `regions` | `country` |
| `appellations` | `region`, et `country` déduit de la région |
| `colors` | `hex`, par exemple `#c9193a` |
| `bottle-formats` | `volume` en litres |
| `countries`, `classifications`, `grapes` | Aucun |

## Erreurs

```json
{ "status": "error", "error": "invalid_page_size" }
```

`error` n'est présent que si le serveur peut préciser la cause.

| Code | `error` | Cause |
|---|---|---|
| 400 | `unknown_parameter` | Paramètre inconnu, ou non accepté par ce type |
| 400 | `invalid_page`, `invalid_page_size`, `invalid_q`, `invalid_include`, `invalid_vintage`, `invalid_in_stock`… | Valeur refusée ou paramètre répété. Le code reprend le nom du paramètre. |
| 401 | | Token absent, expiré ou refusé |
| 403 | | Droit insuffisant |
| 404 | `unknown_type` | Type inconnu |
| 404 | `object_not_found` | Objet introuvable |
| 404 | `content_not_found` | Document sans contenu |
| 404 | `cellar_not_found` | Aucune cave sur ce serveur pour ce compte |
| 405 | | Méthode non acceptée |
| 503 | `cellar_unavailable` | Cave verrouillée ou illisible : réessayez plus tard |
| 503 | | Autorisation momentanément impossible : réessayez plus tard |

Les noms de paramètres respectent les majuscules : `pageSize`, pas `pagesize`.

## Confidentialité

Les réponses ne doivent pas être mises en cache (`Cache-Control: no-store`). PLOUD n'écrit pas le texte recherché dans ses journaux avec les réglages fournis. Votre serveur web ou votre proxy peut en revanche enregistrer l'adresse complète des requêtes, `q` compris : c'est souvent le cas d'IIS. Désactivez l'enregistrement de la chaîne de requête si vous voulez l'éviter.
