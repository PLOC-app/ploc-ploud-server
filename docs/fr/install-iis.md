# Installer PLOUD sur IIS

🌐 [English](../en/install-iis.md) | **Français**

Ce guide installe PLOUD comme site web sur Windows Server avec IIS. Les exemples utilisent :

- Site et pool d'applications : `ploud`
- Dossier : `C:\inetpub\ploud`
- Adresse : `ploud.example.com`

Lancez les commandes destinées au serveur dans **Windows PowerShell, en tant qu'administrateur**.

## 1. Installer les prérequis

1. Installez IIS depuis **Gestionnaire de serveur > Ajouter des rôles et des fonctionnalités > Serveur Web (IIS)**.
2. Installez le **Hosting Bundle ASP.NET Core 10** depuis la [page de téléchargement de .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0). Installez-le après IIS, sinon IIS ne le détectera pas. L'installation peut redémarrer IIS et interrompre brièvement les autres sites.

## 2. Publier l'application

Sur un ordinateur équipé du SDK .NET 10, à la racine de ce dépôt :

Au préalable, [téléchargez les textes](api-v2.md#télécharger-les-textes) si vous utilisez les traductions de l'API v2.

```powershell
dotnet publish Ploc.Ploud.Api/Ploc.Ploud.Api.csproj -c Release -r win-x64 --self-contained false -o publish
```

Copiez le contenu de `publish` dans `C:\inetpub\ploud` sur le serveur.

## 3. Créer le site

1. Dans le **Gestionnaire des services Internet (IIS)**, créez un pool d'applications nommé `ploud`. Réglez **Version du CLR .NET** sur **Aucun code managé**.
2. Créez un site web nommé `ploud` avec ce pool et le dossier `C:\inetpub\ploud`.
3. Ajoutez une liaison **https** pour `ploud.example.com` et sélectionnez son certificat. Si vous n'en avez pas, un outil comme [win-acme](https://www.win-acme.com/) permet d'obtenir un certificat Let's Encrypt gratuit.

Ne partagez pas le pool avec un autre site : chaque site PLOUD doit avoir le sien.

## 4. Créer le dossier des données

Les caves sont stockées dans le dossier `data`. Le pool d'applications doit pouvoir y écrire :

```powershell
New-Item -ItemType Directory -Force "C:\inetpub\ploud\data"
icacls "C:\inetpub\ploud\data" /grant "IIS AppPool\ploud:(OI)(CI)M"
```

## 5. Créer la clé de chiffrement

Créez la clé vous-même, **avant la première synchronisation**, pour que les administrateurs puissent la sauvegarder :

```powershell
$regiis = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\aspnet_regiis.exe"
& $regiis -pc "PLOUD" -size 2048 -exp
& $regiis -pa "PLOUD" "IIS AppPool\ploud"
```

Si un autre site PLOUD tourne déjà sur ce serveur, ignorez la ligne `-pc` : la clé est partagée, et seul le nouveau pool a besoin d'y accéder.

Ne renommez pas le pool ensuite. Son accès à la clé et à `data` est lié à son nom.

## 6. Vérifier l'installation

Depuis l'extérieur de votre réseau, ouvrez `https://ploud.example.com/v1/status`. Vous devez voir `"status":"success"` et une valeur `url` qui commence par `https://`.

En cas d'erreur, voir [Dépannage](maintenance.md#dépannage).

## 7. Ajouter vos clés PLOUD

Une fois l'adresse publique opérationnelle, [demandez vos clés par e-mail](configuration.md#obtenir-vos-clés).

Quand vous les recevez, créez `C:\inetpub\ploud\appsettings.Production.json` :

```json
{
  "Ploud": {
    "PublicKey": "votre-clé-publique",
    "PrivateKey": "votre-clé-privée",
    "HmacKey": "votre-clé-hmac"
  }
}
```

Utilisez ce fichier plutôt que `appsettings.json`, qui est remplacé à chaque mise à jour. Recyclez ensuite le pool :

```powershell
Restart-WebAppPool ploud
```

## Étapes suivantes

1. [Associez PLOC à votre serveur](configuration.md#associer-ploc).
2. [Mettez en place les sauvegardes](maintenance.md#sauvegarder-iis), y compris celle de la clé de chiffrement.
