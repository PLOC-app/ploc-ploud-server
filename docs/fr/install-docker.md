# Installer PLOUD avec Docker

🌐 [English](../en/install-docker.md) | **Français**

Ce guide convient aux serveurs Linux, aux NAS Synology et aux Mac, avec un processeur Intel/AMD (x64) ou ARM64.

## 1. Installer Docker

| Système | À installer |
|---|---|
| Linux | [Docker Engine](https://docs.docker.com/engine/install/) avec le plugin Compose |
| Mac | [Docker Desktop](https://docs.docker.com/desktop/setup/install/mac-install/) |
| Synology | **Container Manager**, depuis le Centre de paquets. Lisez d'abord [NAS Synology](#nas-synology). |

## 2. Récupérer PLOUD

```bash
git clone https://github.com/PLOC-app/ploc-ploud-server.git
```

Sans git, par exemple sur un NAS, utilisez **Code > Download ZIP** sur [GitHub](https://github.com/PLOC-app/ploc-ploud-server) et décompressez l'archive.

Créez ensuite `.env` à partir du fichier d'exemple :

```bash
cd ploc-ploud-server && cp .env.example .env
```

Laissez les clés telles quelles pour l'instant : vous les ajouterez à l'[étape 6](#6-ajouter-vos-clés). `.env` contient ces réglages :

| Réglage | Signification |
|---|---|
| `PLOUD_PUBLIC_KEY`, `PLOUD_PRIVATE_KEY`, `PLOUD_HMAC_KEY` | Vos clés PLOUD. Gardez les apostrophes : elles protègent les caractères spéciaux comme `$`. |
| `PLOUD_FEATURE_API`, `PLOUD_FEATURE_WEB` | Activent l'API v2 et le front web, `true` par défaut. Voir [Configuration](configuration.md#réglages). |
| `PLOUD_BIND` | `127.0.0.1` n'accepte que les connexions de cette machine, ce qui convient à un proxy inversé installé sur la même machine. `0.0.0.0` accepte les connexions du réseau. |
| `PLOUD_PORT` | Port sur cette machine, `8080` par défaut |

`.env` contiendra des secrets. Ne le partagez pas et ne le commitez pas.

## 3. Démarrer PLOUD

Au préalable, [téléchargez les textes](api-v2.md#télécharger-les-textes) si vous utilisez les traductions de l'API v2.

```bash
docker compose up -d --build
```

La première construction télécharge l'image du SDK .NET et peut prendre plusieurs minutes.

## 4. Vérifier l'installation

```bash
curl http://localhost:8080/v1/status
```

La réponse doit contenir `"status":"success"`. Sinon, consultez les journaux :

```bash
docker compose logs ploud
```

L'avertissement `Failed to determine the https port for redirect` est normal : HTTPS est traité à l'étape suivante.

## 5. Ajouter HTTPS

Le conteneur ne parle que HTTP. Placez devant lui un proxy inversé qui fournit HTTPS, par exemple Caddy, nginx ou celui intégré à DSM de Synology. Le proxy doit :

- transmettre les requêtes à `http://localhost:8080`
- conserver l'en-tête `Host` d'origine
- envoyer `X-Forwarded-Proto: https`
- accepter les envois volumineux, car une première synchronisation envoie toute la cave

Ouvrez ensuite `https://ploud.example.com/v1/status`. La valeur `url` doit être votre adresse publique et **commencer par `https://`**. PLOUD construit ses liens de téléchargement à partir de cette adresse : corrigez les en-têtes du proxy si elle est fausse.

PLOUD fait confiance à ces en-têtes quel que soit le client. N'exposez jamais le port 8080 directement sur internet.

Si votre proxy tourne lui-même dans un conteneur, `localhost` ne mène pas à PLOUD. Placez les deux conteneurs sur le même réseau Docker et transmettez les requêtes à `http://ploud:8080`.

## 6. Ajouter vos clés

Une fois l'adresse publique opérationnelle, [demandez vos clés par e-mail](configuration.md#obtenir-vos-clés). Quand vous les recevez, placez-les dans `.env`, puis lancez :

```bash
docker compose up -d
```

## Après un redémarrage

PLOUD redémarre avec Docker, sauf si vous l'avez arrêté vous-même. Vérifiez que Docker démarre avec la machine :

- **Linux :** `sudo systemctl enable docker`
- **Mac :** dans Docker Desktop, activez le lancement à l'ouverture de session, sous **Settings > General**.
- **Synology :** Container Manager démarre normalement avec le NAS.

## Où sont vos données

Deux volumes Docker conservent vos données quand le conteneur est mis à jour ou recréé :

| Volume | Contenu |
|---|---|
| `ploud_data` | Les caves et les documents |
| `ploud_config` | La clé de chiffrement qui rend les caves lisibles |

**Les deux sont indispensables.** Sans `ploud_config`, les caves sont illisibles.

> `docker compose down -v` supprime les deux volumes. Pour arrêter PLOUD, utilisez `docker compose down` sans `-v`.
>
> Dans Container Manager de Synology, n'utilisez jamais **Nettoyer** ni **Supprimer** sur le projet sans sauvegarde : ces actions peuvent supprimer ces volumes.

## NAS Synology

Container Manager n'est disponible que sur certains modèles. Vérifiez qu'il apparaît dans le **Centre de paquets** du vôtre.

1. Installez **Container Manager**.
2. Copiez ce dépôt sur le NAS, par exemple dans `/volume1/docker/ploud`, avec un fichier `.env` copié depuis `.env.example`. Dans File Station, les fichiers dont le nom commence par un point peuvent être masqués. Puis [téléchargez les textes](api-v2.md#télécharger-les-textes) si vous utilisez les traductions de l'API v2.
3. Dans **Container Manager > Projet**, créez un projet nommé `ploud`, choisissez ce dossier et utilisez le fichier `docker-compose.yml` existant. Construisez-le et démarrez-le.
4. Dans **Panneau de configuration > Portail de connexion > Avancé > Proxy inversé**, créez une règle :

   | | Source | Destination |
   |---|---|---|
   | Protocole | HTTPS | HTTP |
   | Nom d'hôte | `ploud.example.com` | `localhost` |
   | Port | `443` | `8080` |

5. Dans **Panneau de configuration > Sécurité > Certificat**, ajoutez un certificat pour `ploud.example.com` et associez-le à la règle. DSM peut en obtenir un gratuit auprès de Let's Encrypt.
6. Vérifiez `https://ploud.example.com/v1/status` comme décrit à l'[étape 5](#5-ajouter-https).
7. [Demandez vos clés](configuration.md#obtenir-vos-clés), ajoutez-les à `.env`, puis arrêtez, construisez et démarrez le projet. Ouvrez `/v1/GrantAccess` : une erreur 400 signifie que les clés n'ont pas été lues.

Les noms des menus peuvent varier selon votre version de DSM.

## Essayer sur un Mac

Suivez les étapes 1 à 4. Le serveur est alors disponible sur `http://localhost:8080`, depuis ce Mac uniquement. Cela confirme que l'image se construit et démarre. Une synchronisation complète avec PLOC demande aussi des clés, donc une adresse HTTPS publique.

## Étapes suivantes

1. [Associez PLOC à votre serveur](configuration.md#associer-ploc).
2. [Mettez en place les sauvegardes](maintenance.md#sauvegarder-docker), y compris celle de la clé de chiffrement.
