# Serveur PLOUD

🌐 [English](README.md) | **Français**

PLOUD est le serveur de synchronisation auto-hébergé de [PLOC](https://www.PLOC.co/), l'application de gestion de cave à vins. Votre cave reste sur votre propre serveur et se synchronise entre vos appareils.

## Choisir votre installation

| Vous avez | Guide |
|---|---|
| Un serveur Windows avec IIS | [Installer sur IIS](docs/fr/install-iis.md) |
| Un NAS Synology, un serveur Linux ou un Mac | [Installer avec Docker](docs/fr/install-docker.md) |

Lisez ensuite :

- [Configuration](docs/fr/configuration.md) : clés, réseau et association avec PLOC
- [Maintenance](docs/fr/maintenance.md) : sauvegardes, mises à jour et dépannage
- [API v2](docs/fr/api-v2.md) : lire et modifier une cave depuis un client web ou un script
- [SDK JavaScript](docs/fr/sdk-js.md) : créer votre propre front web
- [Fichier OpenAPI](docs/openapi-v2.yaml) : importer l'API v2 dans [Postman](docs/fr/api-v2.md#postman), Bruno ou Insomnia

## Avant de commencer

Il vous faut :

- **Un accès sortant à internet.** Le serveur vérifie chaque requête auprès de `api.PLOC.co`.
- **Une adresse HTTPS publique**, accessible depuis internet, par exemple `https://ploud.example.com`. Le HTTP simple n'est pas accepté.
- **Des clés PLOUD**, que nous vous envoyons par e-mail une fois cette adresse opérationnelle. Voir [Obtenir vos clés](docs/fr/configuration.md#obtenir-vos-clés).

> **Choisissez bien votre plateforme.** Les données créées sous IIS sont illisibles par une installation Docker, et inversement. Voir [Changer de serveur](docs/fr/maintenance.md#changer-de-serveur).

## Lire et modifier votre cave avec l'API

En plus de la synchronisation avec PLOC, le serveur propose l'[API v2](docs/fr/api-v2.md), en JSON, pour votre propre client web, script ou assistant :

- **Lire :** vins, casiers, entrées et sorties de bouteilles, notes de dégustation et documents, avec recherche et filtres.
- **Analyser :** des [statistiques](docs/fr/api-v2.md#statistiques) sur les vins, les mouvements, les casiers et les dégustations, et les [anomalies](docs/fr/api-v2.md#anomalies) détectées dans la cave.
- **Modifier :** [ajouter, modifier et supprimer](docs/fr/api-v2.md#écrire-dans-la-cave) la plupart des objets, un par un ou par lots. Les appareils PLOC reçoivent les changements en se synchronisant.
- **Entretenir :** [optimiser le fichier de la cave](docs/fr/api-v2.md#optimiser-le-fichier) pour libérer de l'espace disque.

Pour lire ou modifier une cave, il faut un token, qui donne accès à une seule cave. L'API est activée par défaut. Si vous ne l'utilisez pas, vous pouvez la [désactiver](docs/fr/configuration.md#réglages) sans effet sur la synchronisation.

## Compiler depuis les sources

Installez le [SDK .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0), puis lancez les tests :

```bash
dotnet test PLOUD.sln
```

Pour tester aussi le [SDK JavaScript](docs/fr/sdk-js.md), installez d'abord [Node](https://nodejs.org/) 20.11 ou plus, puis lancez dans `sdk/js` :

```bash
npm ci && npm test
```

Après une modification de `docs/openapi-v2.yaml`, lancez-y `npm run generate`. Node n'est pas nécessaire pour compiler ou publier le serveur.

Si vous utilisez les traductions de l'API v2, [téléchargez les textes](docs/fr/api-v2.md#télécharger-les-textes) avant chaque compilation. Ils ne sont pas dans le dépôt :

```bash
dotnet run scripts/sync-translations.cs
```

Pour publier le serveur, suivez le guide [IIS](docs/fr/install-iis.md) ou [Docker](docs/fr/install-docker.md).

## Licence

[MIT](LICENSE)
