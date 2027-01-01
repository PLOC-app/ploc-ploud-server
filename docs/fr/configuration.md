# Configuration

🌐 [English](../en/configuration.md) | **Français**

## Réglages

| Nom dans `appsettings` | Docker (`.env`) | Rôle |
|---|---|---|
| `Ploud:PublicKey` | `PLOUD_PUBLIC_KEY` | Identifie votre serveur auprès de PLOC |
| `Ploud:PrivateKey` | `PLOUD_PRIVATE_KEY` | Protège l'export et l'import de la clé de chiffrement |
| `Ploud:HmacKey` | `PLOUD_HMAC_KEY` | Signe le lien qui associe PLOC à votre serveur |
| `Ploud:VerifySignature` | Non exposé | Contrôle la signature de chaque requête. Laissez-le à `true`. |
| `Ploud:Features:Api` | `PLOUD_FEATURE_API` | Active l'[API v2](api-v2.md). `true` par défaut. |
| `Ploud:Features:Web` | `PLOUD_FEATURE_WEB` | Active le front web, qui a besoin de l'API v2. `true` par défaut. |

- **IIS :** placez vos valeurs dans `appsettings.Production.json`, à côté de `appsettings.json`, puis recyclez le pool d'applications.
- **Docker :** placez vos valeurs dans `.env`, puis lancez `docker compose up -d`.

Désactiver l'API v2 désactive aussi le front web, mais ne change rien à la synchronisation avec PLOC. L'adresse `/version` de votre serveur indique dans `features` ce qui est actif.

Ces deux réglages acceptent `true` ou `false`. Par exemple, pour désactiver l'API v2 dans `appsettings.Production.json` :

```json
{
  "Ploud": {
    "Features": {
      "Api": false
    }
  }
}
```

Le dossier des données est toujours `data`, dans le dossier de l'application. Aucun réglage ne permet de le changer.

## Obtenir vos clés

Pour l'instant, les clés sont fournies par e-mail :

1. Installez PLOUD et mettez en place son adresse HTTPS publique.
2. Depuis l'extérieur de votre réseau, par exemple sur un téléphone en données mobiles, ouvrez `https://ploud.example.com/v1/status` avec votre propre adresse. La page doit afficher `"status":"success"` sans alerte de certificat.
3. Écrivez à [lapaire@PLOC.co](mailto:lapaire@PLOC.co) en indiquant cette adresse, par exemple `https://ploud.example.com`.
4. Ajoutez les clés reçues à vos [réglages](#réglages).

L'adresse doit être **accessible depuis internet, en HTTPS uniquement**. Une adresse locale comme `http://192.168.1.10:8080` ne convient pas.

N'envoyez jamais vos clés à qui que ce soit et ne les publiez pas.

## Associer PLOC

À faire une fois vos clés en place.

1. Dans un navigateur internet, ouvrez `/v1/GrantAccess` à l'adresse de votre serveur, par exemple `https://ploud.example.com/v1/GrantAccess`.
2. Vous êtes redirigé vers une page de `app.PLOC.pro`. Connectez-vous avec vos identifiants PLOC.

Votre accès PLOUD personnalisé est configuré.

Pour dissocier votre serveur, ouvrez `/v1/RevokeAccess` de la même façon.

Si l'une de ces pages renvoie une erreur 400, la clé publique ou la clé HMAC est absente.

## Réseau

- **Entrant :** HTTPS, depuis internet.
- **Sortant :** HTTPS vers `api.PLOC.co`. Sans cet accès, les synchronisations échouent.
- **Horloge :** le serveur doit être à l'heure. Les requêtes décalées de plus de 20 minutes sont refusées.
