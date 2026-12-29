# Install PLOUD with Docker

🌐 **English** | [Français](../fr/install-docker.md)

This guide works on Linux servers, Synology NAS and Macs, with Intel/AMD (x64) or ARM64 processors.

## 1. Install Docker

| System | What to install |
|---|---|
| Linux | [Docker Engine](https://docs.docker.com/engine/install/) with the Compose plugin |
| Mac | [Docker Desktop](https://docs.docker.com/desktop/setup/install/mac-install/) |
| Synology | **Container Manager**, from Package Center. See [Synology NAS](#synology-nas) first. |

## 2. Get PLOUD

```bash
git clone https://github.com/PLOC-app/ploc-ploud-server.git
```

Without git, for example on a NAS, use **Code > Download ZIP** on [GitHub](https://github.com/PLOC-app/ploc-ploud-server) and unzip it.

Then create `.env` from the example file:

```bash
cd ploc-ploud-server && cp .env.example .env
```

Leave the keys as they are for now: you will add them in [step 6](#6-add-your-keys). `.env` contains these settings:

| Setting | Meaning |
|---|---|
| `PLOUD_PUBLIC_KEY`, `PLOUD_PRIVATE_KEY`, `PLOUD_HMAC_KEY` | Your PLOUD keys. Keep the single quotes: they protect special characters such as `$`. |
| `PLOUD_FEATURE_API`, `PLOUD_FEATURE_WEB` | Enable API v2 and the web front end, `true` by default. See [Configuration](configuration.md#settings). |
| `PLOUD_BIND` | `127.0.0.1` accepts connections from this machine only, which suits a reverse proxy on the same machine. `0.0.0.0` accepts connections from the network. |
| `PLOUD_PORT` | Port on this machine, `8080` by default |

`.env` will contain secrets. Do not share or commit it.

## 3. Start PLOUD

First, [download the texts](api-v2.md#download-the-texts) if you use the API v2 translations.

```bash
docker compose up -d --build
```

The first build downloads the .NET SDK image and can take several minutes.

## 4. Check the installation

```bash
curl http://localhost:8080/v1/status
```

The response should contain `"status":"success"`. If not, look at the logs:

```bash
docker compose logs ploud
```

The warning `Failed to determine the https port for redirect` is normal: HTTPS is handled in the next step.

## 5. Add HTTPS

The container only speaks HTTP. Put a reverse proxy in front of it to provide HTTPS, for example Caddy, nginx or the one built into Synology DSM. The proxy must:

- forward requests to `http://localhost:8080`
- keep the original `Host` header
- send `X-Forwarded-Proto: https`
- accept large uploads, since a first sync sends the whole cellar

Then open `https://ploud.example.com/v1/status`. The `url` value must be your public address and **start with `https://`**. PLOUD builds its download links from this address, so fix the proxy headers if it is wrong.

PLOUD trusts these headers from any client. Never expose port 8080 directly to the internet.

If your proxy itself runs in a container, `localhost` does not reach PLOUD. Put both containers on the same Docker network and forward to `http://ploud:8080`.

## 6. Add your keys

Once the public address works, [request your keys by email](configuration.md#get-your-keys). When you receive them, put them in `.env`, then run:

```bash
docker compose up -d
```

## After a reboot

PLOUD restarts with Docker, unless you stopped it yourself. Make sure Docker starts with the machine:

- **Linux:** `sudo systemctl enable docker`
- **Mac:** in Docker Desktop, turn on the option to start when you sign in, under **Settings > General**.
- **Synology:** Container Manager normally starts with the NAS.

## Where your data lives

Two Docker volumes keep your data when the container is updated or recreated:

| Volume | Contents |
|---|---|
| `ploud_data` | Cellars and documents |
| `ploud_config` | The encryption key that makes the cellars readable |

**Both are essential.** Without `ploud_config`, the cellars cannot be read.

> `docker compose down -v` deletes both volumes. To stop PLOUD, use `docker compose down` without `-v`.
>
> In Synology Container Manager, never use **Clean** or **Delete** on the project without a backup: they can remove these volumes.

## Synology NAS

Container Manager is only available on some models. Check that it appears in **Package Center** on yours.

1. Install **Container Manager**.
2. Copy this repository to the NAS, for example to `/volume1/docker/ploud`, with a `.env` file copied from `.env.example`. In File Station, files starting with a dot may be hidden. Then [download the texts](api-v2.md#download-the-texts) if you use the API v2 translations.
3. In **Container Manager > Project**, create a project named `ploud`, choose that folder and use the existing `docker-compose.yml`. Build and start it.
4. In **Control Panel > Login Portal > Advanced > Reverse Proxy**, create a rule:

   | | Source | Destination |
   |---|---|---|
   | Protocol | HTTPS | HTTP |
   | Hostname | `ploud.example.com` | `localhost` |
   | Port | `443` | `8080` |

5. In **Control Panel > Security > Certificate**, add a certificate for `ploud.example.com` and assign it to the rule. DSM can get a free one from Let's Encrypt.
6. Check `https://ploud.example.com/v1/status` as described in [step 5](#5-add-https).
7. [Request your keys](configuration.md#get-your-keys), add them to `.env`, then stop, build and start the project. Open `/v1/GrantAccess`: an error 400 means that the keys were not read.

Menu names can vary with your DSM version.

## Try it on a Mac

Follow steps 1 to 4. The server is then available at `http://localhost:8080`, on that Mac only. This confirms that the image builds and starts. A full sync with PLOC also needs keys, and therefore a public HTTPS address.

## Next steps

1. [Connect PLOC to your server](configuration.md#connect-ploc).
2. [Set up backups](maintenance.md#back-up-docker), including the encryption key.
