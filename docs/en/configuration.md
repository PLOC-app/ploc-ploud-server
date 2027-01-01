# Configuration

🌐 **English** | [Français](../fr/configuration.md)

## Settings

| `appsettings` name | Docker (`.env`) | Purpose |
|---|---|---|
| `Ploud:PublicKey` | `PLOUD_PUBLIC_KEY` | Identifies your server to PLOC |
| `Ploud:PrivateKey` | `PLOUD_PRIVATE_KEY` | Protects the export and import of the encryption key |
| `Ploud:HmacKey` | `PLOUD_HMAC_KEY` | Signs the link that connects PLOC to your server |
| `Ploud:VerifySignature` | Not exposed | Checks the signature of each request. Leave it set to `true`. |
| `Ploud:Features:Api` | `PLOUD_FEATURE_API` | Enables [API v2](api-v2.md). `true` by default. |
| `Ploud:Features:Web` | `PLOUD_FEATURE_WEB` | Enables the web front end, which needs API v2. `true` by default. |

- **IIS:** put your values in `appsettings.Production.json`, next to `appsettings.json`, then recycle the application pool.
- **Docker:** put your values in `.env`, then run `docker compose up -d`.

Disabling API v2 also disables the web front end, but does not affect syncing with PLOC. The `/version` address of your server shows what is active under `features`.

Both settings accept `true` or `false`. For example, to disable API v2 in `appsettings.Production.json`:

```json
{
  "Ploud": {
    "Features": {
      "Api": false
    }
  }
}
```

The data folder is always `data`, inside the application folder. It cannot be changed in the settings.

## Get your keys

For now, keys are provided by email:

1. Install PLOUD and set up its public HTTPS address.
2. From outside your network, for example on a phone using mobile data, open `https://ploud.example.com/v1/status` with your own address. It must show `"status":"success"` without a certificate warning.
3. Write to [lapaire@PLOC.co](mailto:lapaire@PLOC.co) and include this address, for example `https://ploud.example.com`.
4. Add the keys you receive to your [settings](#settings).

The address must be **reachable from the internet, over HTTPS only**. A local address such as `http://192.168.1.10:8080` cannot be used.

Never send your keys to anyone, and do not publish them.

## Connect PLOC

Do this once your keys are in place.

1. In a web browser, open `/v1/GrantAccess` on your server's address, for example `https://ploud.example.com/v1/GrantAccess`.
2. You are redirected to a page on `app.PLOC.pro`. Sign in with your PLOC account.

Your personal PLOUD access is now set up.

To disconnect your server, open `/v1/RevokeAccess` in the same way.

If either page returns an error 400, the public key or the HMAC key is missing.

## Network

- **Inbound:** HTTPS, from the internet.
- **Outbound:** HTTPS to `api.PLOC.co`. Without it, sync requests fail.
- **Clock:** the server's clock must be accurate. Requests more than 20 minutes off are refused.
