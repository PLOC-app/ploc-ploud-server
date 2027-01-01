# SDK JavaScript

🌐 [English](../en/sdk-js.md) | **Français**

Le SDK JavaScript sert à créer votre propre front web pour votre cave. Il couvre toute l'[API v2](api-v2.md), sans interface, sans framework et sans dépendance. PLOUD le fournit lui-même, dans la même version que le serveur.

Il fonctionne dans les navigateurs récents et avec Node 20 ou plus.

## Premiers pas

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

Si votre front n'est lié qu'à un seul serveur, importez le SDK depuis ce serveur, comme ici. S'il se connecte au serveur de chaque utilisateur, copiez [ploud.js](../../sdk/js/src/ploud.js) dans votre projet et indiquez `baseUrl` : importer du code depuis une adresse saisie reviendrait à lui donner accès à votre page.

Pour TypeScript, copiez aussi [ploud.d.ts](../../sdk/js/src/ploud.d.ts) et [schema.d.ts](../../sdk/js/src/schema.d.ts) à côté de `ploud.js`.

| Option | Rôle | Défaut |
|---|---|---|
| `baseUrl` | Adresse du serveur, en `https`, sauf pour `localhost` | Le serveur qui a fourni le SDK |
| `token` | Le token, ou une fonction qui le renvoie, lue à chaque requête. À n'utiliser que si vous gérez vous-même la [connexion](#connexion) | Celui de la connexion |
| `onUnauthorized` | Fonction appelée si le token est refusé. Elle renvoie un nouveau token, ou `null` | Aucune |
| `language` | Langue des textes | Celle du navigateur |
| `retry` | Nombre de nouvelles tentatives | 2 |
| `timeout` | Délai d'une requête, en millisecondes. Les envois et téléchargements de documents, les lots et `optimize` ont au moins 2 minutes. `Infinity` désactive ce délai | 30 000 |
| `storage` | Où garder la session : un objet avec `getItem`, `setItem` et `removeItem` | `sessionStorage` |
| `fetch` | Remplace `fetch`, par exemple dans vos tests | `fetch` |

Toute méthode qui envoie une requête accepte en dernier `{ signal, timeout, language }`. `signal` permet d'annuler avec un `AbortController`. `objectUrl` n'accepte pas `language`.

## Connexion

`signIn` envoie la personne sur la page de connexion de PLOC, puis elle revient sur votre page. Votre front ne voit jamais son mot de passe.

1. Appelez `ploud.auth.complete()` à chaque chargement de la page. Au retour de PLOC, cette méthode termine la connexion. Sinon, elle retrouve la session de l'onglet. Elle renvoie `{ access, expires }`, ou `null` si personne n'est connecté.
2. Appelez `ploud.auth.signIn()` quand la personne clique sur votre bouton.

Utilisez un seul client par page. Si votre front a un routeur, appelez `complete()` avant de le démarrer : la réponse de PLOC arrive après le `#` de l'adresse.

| Option de `signIn` | Rôle | Défaut |
|---|---|---|
| `access` | Droit demandé, `read` ou `write` | `read` |
| `returnUrl` | Page de retour, sur le même site | La page actuelle |

- Votre page doit être en `https`, avec un nom de domaine. PLOC refuse `localhost` : pendant le développement, utilisez l'option [`token`](#token).
- La personne voit le nom de domaine de votre site et le droit demandé, puis accepte ou refuse. PLOC le redemande à chaque connexion.
- Si votre site a une politique de sécurité (CSP), autorisez `https://api.PLOC.co` dans `connect-src`, en plus du serveur PLOUD.
- La session reste dans `sessionStorage` : elle disparaît avec l'onglet. Elle prend aussi fin si le token est refusé, expiré ou révoqué.
- Pour déconnecter, appelez `ploud.token.revoke()`.
- `complete` échoue avec l'un de ces `code` : `access_denied` si la personne a refusé, `sign_in_unavailable` si PLOC est indisponible, `wrong_server` si le compte est rattaché à un autre serveur PLOUD, `sign_in_mismatch` si la demande ne vient pas de cet onglet, `code_refused` si le code a expiré, ou `sign_in_failed`. Proposez alors de recommencer, sauf pour `wrong_server` : `error.server` donne l'adresse du serveur du compte.

## Méthodes

| Espace | Méthodes |
|---|---|
| `wines`, `rackItems`, `tastingNotes`, `orders`, `countries`, `regions`, `appellations`, `classifications`, `colors`, `grapes`, `bottleFormats`, `owners`, `vendors` | `list`, `all`, `pages`, `get`, `create`, `update`, `delete` |
| `racks` | Les mêmes, et `duplicate` |
| `documents` | `list`, `all`, `pages`, `get`, `create`, `upload`, `content`, `objectUrl`, `delete` |
| `cellar` | `summary`, `batch`, `optimize` |
| `stats` | `wines`, `orders`, `racks`, `tastingNotes` |
| `issues` | `list`, `all`, `pages` |
| `tastingNoteTemplates` | `list`, `get`, `create`, `delete` |
| `translations` | `get`, `languages` |
| `auth` | `signIn`, `complete` |
| `token` | `get`, `renew`, `revoke` |
| `server` | `version`, `sdkVersion` |

`ploud.close()` libère les images et refuse les appels suivants.

Les champs et les filtres portent les mêmes noms que dans l'[API v2](api-v2.md).

## Lire

```js
import { NONE } from "https://ploud.example.com/v2/sdk/ploud.js";

const page = await ploud.wines.list({ vintage: [2018, 2019], region: NONE, page: 2 });
const wine = await ploud.wines.get("w1");
const byColor = await ploud.stats.wines({ groupBy: ["color"], sort: "bottles", limit: 5 });

for await (const { items } of ploud.orders.pages({ direction: "out" })) {
  console.log(items.length);
}
```

- `list` renvoie une page, `all` tous les objets, `pages` les pages une par une.
- `NONE` cherche les objets dont le champ n'est pas renseigné.
- Si le nombre d'objets change pendant la lecture, `all` recommence, trois fois au plus, et `pages` échoue avec `list_changed`. Une modification qui ne change pas ce nombre n'est pas détectée.
- `all` ne renvoie pas les `translations` des pages. Utilisez `ploud.translations.get()`.

## Écrire

```js
const { object: created } = await ploud.wines.create({ name: "Château Exemple", vintage: 2018, appellation: "2719" });
await ploud.wines.update(created, { note: 92 });

const order = await ploud.orders.get("o1");
await ploud.cellar.batch([
  { action: "update", type: "order", id: order.id, timestamp: order.timestamp, data: { occasion: "party" } },
  { action: "create", type: "order", data: { wine: created.id, consumptions: 1, occasion: "enjoy" } }
]);
```

- `update` et `delete` prennent l'objet lu, car ils ont besoin de son `id` et de son `timestamp`.
- La réponse contient `saved` et `deleted`, comme dans l'API. `object` est l'objet concerné, ou `null` s'il a été supprimé ou si rien n'a changé.
- Une écriture modifie parfois d'autres objets, par exemple le vin d'une commande. Mettez votre affichage à jour avec `saved` et `deleted`.
- Le SDK choisit l'`id` des objets créés, ce qui permet de réessayer sans créer de doublon.

## Images et fichiers

```js
const { object: label } = await ploud.documents.upload({
  name: "Étiquette",
  parent: { type: "wine", id: "w1" },
  usage: "image",
  file: input.files[0]
});

const image = await ploud.documents.objectUrl(label.id);
img.src = image.url;
```

- Une balise `img` ne peut pas envoyer votre token : `objectUrl` télécharge le document et lui donne une adresse locale. Appelez `image.release()` quand il n'est plus affiché.
- `content` renvoie le fichier dans `blob`, sans adresse.
- Les fichiers d'un envoi ne dépassent pas 20 Mo au total.
- N'affichez un document que dans une balise `img`. Un fichier HTML ou SVG ouvert dans votre page pourrait lire votre token.

## Erreurs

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

| Classe | Cause | Propriétés utiles |
|---|---|---|
| `PloudApiError` | Le serveur a refusé la requête | `status`, `code`, `parameter`, `operation`, `count` |
| `PloudNetworkError` | Pas de réponse lisible | `outcome`, `objectId` |
| `PloudTimeoutError` | Délai dépassé. C'est aussi une `PloudNetworkError` | `outcome`, `objectId` |
| `PloudError` | Classe commune aux trois autres, et erreurs du SDK lui-même | `code` : `list_changed`, `client_closed`, `document_too_large` ou un code de [connexion](#connexion) |

- `code` reprend les [erreurs de l'API](api-v2.md#erreurs). Il vaut `null` si le serveur ne donne pas de cause.
- `outcome` vaut `unknown` pour une écriture sans réponse : elle a peut-être été enregistrée. Vérifiez avec `get` et `objectId`. Pour un lot, `objectId` vaut `null` : choisissez vous-même l'`id` des créations si vous voulez pouvoir vérifier.
- Le SDK réessaie les lectures après une erreur réseau ou un code 503. Il ne réessaie une écriture que si PLOUD lui-même a répondu 503, et jamais `racks.duplicate` ni `cellar.optimize`.

## Token

Si vous obtenez le token autrement que par `ploud.auth`, donnez-le au SDK :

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

- Le SDK ne garde pas le token que vous lui donnez. Il ne renouvelle aucun token tout seul : utilisez `ploud.token.get()` pour lire sa date d'expiration et `ploud.token.renew()` pour le prolonger.
- Si plusieurs requêtes sont refusées en même temps, `onUnauthorized` n'est appelée qu'une fois. N'appelez pas ce même client dans cette fonction.
- `ploud.token.revoke()` révoque le token et ferme le client, même si le token était déjà refusé.
- Un script malveillant dans votre page peut lire le token. Évitez `localStorage`, et demandez un token `read` si votre front n'écrit pas.

## Versions

`ploud.server.sdkVersion()` donne la version du SDK fourni par le serveur. `ploud.server.version()` donne celle du serveur et indique si l'API v2 est active. Un serveur plus ancien que votre copie du SDK peut répondre 404 ou `unknown_parameter` à une nouveauté.
