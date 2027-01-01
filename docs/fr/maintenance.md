# Maintenance

🌐 [English](../en/maintenance.md) | **Français**

## Que sauvegarder

Sauvegardez toujours ces trois éléments :

1. **Les données** : caves et documents.
2. **La clé de chiffrement** : sans elle, les caves sont illisibles, même avec une copie parfaite des données.
3. **Vos réglages** : `.env` (Docker) ou `appsettings.Production.json` (IIS). Ils contiennent vos clés PLOUD.

Gardez la sauvegarde hors du serveur. Conservez la clé de chiffrement et les réglages dans un endroit privé, séparé des données : toute personne qui possède la clé et les données peut lire vos caves.

## Sauvegarder IIS

Arrêtez le pool pour qu'aucun fichier ne change pendant la copie, puis copiez les données :

```powershell
Stop-WebAppPool ploud
while ((Get-WebAppPoolState ploud).Value -ne 'Stopped') { Start-Sleep 1 }
robocopy "C:\inetpub\ploud\data" "D:\Backup\ploud\data" /E
Copy-Item "C:\inetpub\ploud\appsettings.Production.json" "D:\Backup\ploud"
Start-WebAppPool ploud
```

La clé de chiffrement **n'est pas dans le dossier du site**. Windows la conserve dans le magasin de clés de la machine, sous le nom `PLOUD`. Exportez-la une fois, puis de nouveau si vous la remplacez :

```powershell
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\aspnet_regiis.exe" -px "PLOUD" "D:\Backup\ploud\ploud-key.xml" -pri
```

Vérifiez que `ploud-key.xml` existe, déplacez-le dans un endroit sûr, puis supprimez-le du serveur.

Si l'accès est refusé, la clé a été créée par PLOUD lui-même et non par un administrateur. Ne la supprimez pas et ne la remplacez pas : [contactez-nous](mailto:lapaire@PLOC.co).

## Restaurer IIS

[Installez PLOUD](install-iis.md) jusqu'à l'étape 4 sur le nouveau serveur et remettez `appsettings.Production.json` en place. **Avant toute synchronisation**, au lieu de créer une nouvelle clé, restaurez l'ancienne et les données :

```powershell
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\aspnet_regiis.exe" -pi "PLOUD" "D:\Backup\ploud\ploud-key.xml" -exp
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\aspnet_regiis.exe" -pa "PLOUD" "IIS AppPool\ploud"
robocopy "D:\Backup\ploud\data" "C:\inetpub\ploud\data" /E
```

Tous les sites PLOUD d'un même serveur Windows partagent cette clé. La remplacer pour l'un la remplace pour tous.

## Sauvegarder Docker

Depuis le dossier du dépôt :

```bash
docker compose stop
```

```bash
mkdir -p backup && docker compose cp ploud:/app/data backup/ && docker compose cp ploud:/app/config backup/
```

```bash
docker compose start
```

Déplacez le dossier `backup` sur une autre machine. La clé est dans `backup/config/ploud.bin`. Elle est créée à l'ouverture de la première cave : le dossier est donc vide sur une nouvelle installation. Copiez aussi `.env`.

Sur un NAS Synology, lancez ces commandes en SSH, depuis le dossier du projet, avec `sudo` devant chaque `docker`.

## Restaurer Docker

[Installez PLOUD](install-docker.md) jusqu'à l'étape 2 sur la nouvelle machine. Placez votre fichier `.env` et le dossier `backup` dans le dossier du dépôt. **Avant toute synchronisation**, lancez :

Au préalable, [téléchargez les textes](api-v2.md#télécharger-les-textes) si vous utilisez les traductions de l'API v2.

```bash
docker compose up -d --build --no-start
```

```bash
docker compose cp backup/data/. ploud:/app/data && docker compose cp backup/config/. ploud:/app/config
```

```bash
docker compose run --rm --no-deps --user root --entrypoint chown ploud -R 1654:1654 /app/data /app/config
```

```bash
docker compose up -d
```

La commande `chown` est indispensable : PLOUD ne tourne pas en root et ne pourrait pas écrire dans les fichiers copiés.

Testez ainsi votre sauvegarde sur une autre machine, pas sur votre serveur en service.

## Mettre à jour

Faites d'abord une sauvegarde.

**IIS**

1. Publiez la nouvelle version comme décrit dans [Installer sur IIS](install-iis.md#2-publier-lapplication) et copiez-la sur le serveur, par exemple dans `C:\Temp\publish`.
2. Installez un Hosting Bundle plus récent si la nouvelle version l'exige.
3. Remplacez les fichiers de l'application :

```powershell
Stop-WebAppPool ploud
while ((Get-WebAppPoolState ploud).Value -ne 'Stopped') { Start-Sleep 1 }
robocopy "C:\Temp\publish" "C:\inetpub\ploud" /E
Start-WebAppPool ploud
```

> N'ajoutez jamais `/MIR` ni `/PURGE` à cette commande. Ces options supprimeraient `data` et vos réglages.

**Docker**

```bash
git pull
```

Puis [téléchargez les textes](api-v2.md#télécharger-les-textes) si vous utilisez les traductions de l'API v2.

```bash
docker compose build --pull && docker compose up -d
```

**Synology**

1. Téléchargez le nouveau ZIP depuis GitHub et remplacez les fichiers du projet. Gardez votre fichier `.env`. Puis [téléchargez les textes](api-v2.md#télécharger-les-textes) si vous utilisez les traductions de l'API v2.
2. Dans **Container Manager > Projet**, arrêtez, construisez et démarrez le projet. N'utilisez ni **Nettoyer** ni **Supprimer**.

Après la mise à jour, ouvrez `/v1/status`, puis synchronisez un appareil.

## Changer de serveur

| De | Vers | Possible ? |
|---|---|---|
| IIS | IIS | Oui, avec les données **et** la clé de chiffrement |
| Docker | Docker | Oui, avec les dossiers `data` **et** `config` |
| IIS | Docker, ou de Docker vers IIS | **Non** |

Windows et Linux protègent différemment la clé de chiffrement de chaque cave. Des données copiées sont donc illisibles sur l'autre plateforme, même avec la même clé. Gardez l'ancien serveur jusqu'à ce que votre cave soit synchronisée sur le nouveau depuis votre appareil.

## Dépannage

| Problème | À vérifier |
|---|---|
| Erreur IIS 500.19 ou 500.31 | Le Hosting Bundle .NET 10 est absent ou a été installé avant IIS. Installez-le ou réparez-le. |
| Erreur IIS 500.30 | L'application n'a pas démarré. Consultez **Observateur d'événements > Journaux Windows > Application**. |
| `/v1/GrantAccess` renvoie une erreur 400 | La clé publique ou la clé HMAC est absente. |
| Synchronisation refusée avec `"error": 15` (horodatage) | Mettez à l'heure le serveur ou l'appareil. |
| Synchronisation refusée avec `"error": 10` (jeton) ou `20` (signature) | Vérifiez la clé publique. |
| La synchronisation échoue avec une erreur HTTP 500 | Vérifiez que le serveur peut joindre `https://api.PLOC.co`, puis consultez les journaux. |
| `url` commence par `http://` dans `/v1/status` | Le proxy inversé n'envoie pas `X-Forwarded-Proto: https`. |
| Les envois volumineux échouent | Augmentez la taille d'envoi et les délais autorisés par le proxy inversé. |
| Caves impossibles à ouvrir après un déplacement ou une restauration | La clé de chiffrement n'a pas été restaurée, ou le pool d'applications ne peut pas la lire. |
