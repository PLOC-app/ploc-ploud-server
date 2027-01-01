# PLOUD server

🌐 **English** | [Français](README.fr.md)

PLOUD is the self-hosted sync server for [PLOC](https://www.PLOC.co/), the wine cellar app. It keeps your cellar on your own server and syncs it between your devices.

## Choose how to install it

| You have | Guide |
|---|---|
| A Windows server with IIS | [Install on IIS](docs/en/install-iis.md) |
| A Synology NAS, a Linux server or a Mac | [Install with Docker](docs/en/install-docker.md) |

Then read:

- [Configuration](docs/en/configuration.md): keys, network and connecting PLOC
- [Maintenance](docs/en/maintenance.md): backups, updates and troubleshooting
- [API v2](docs/en/api-v2.md): read and change a cellar from a web client or a script
- [JavaScript SDK](docs/en/sdk-js.md): build your own web front end
- [OpenAPI file](docs/openapi-v2.yaml): import API v2 into [Postman](docs/en/api-v2.md#postman), Bruno or Insomnia

## Before you start

You need:

- **Outbound internet access.** The server checks every request with `api.PLOC.co`.
- **A public HTTPS address**, reachable from the internet, for example `https://ploud.example.com`. Plain HTTP is not accepted.
- **PLOUD keys**, which we send you by email once that address works. See [Get your keys](docs/en/configuration.md#get-your-keys).

> **Choose your platform with care.** Data created on IIS cannot be read by a Docker installation, or the other way round. See [Moving to another server](docs/en/maintenance.md#moving-to-another-server).

## Read and change your cellar with the API

Besides syncing with PLOC, the server provides [API v2](docs/en/api-v2.md), in JSON, for your own web client, script or assistant:

- **Read:** wines, racks, bottles in and out, tasting notes and documents, with search and filters.
- **Analyze:** [statistics](docs/en/api-v2.md#statistics) about wines, movements, racks and tastings, and [issues](docs/en/api-v2.md#issues) found in the cellar.
- **Change:** [add, edit and delete](docs/en/api-v2.md#writing-to-the-cellar) most objects, one by one or in batches. PLOC devices receive the changes when they sync.
- **Maintain:** [optimize the cellar file](docs/en/api-v2.md#optimize-the-file) to free up disk space.

Reading or changing a cellar requires a token, which gives access to one cellar only. The API is enabled by default. If you do not use it, you can [disable it](docs/en/configuration.md#settings) without affecting syncing.

## Build from source

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), then run the tests:

```bash
dotnet test PLOUD.sln
```

To also test the [JavaScript SDK](docs/en/sdk-js.md), install [Node](https://nodejs.org/) 20.11 or later first, then run in `sdk/js`:

```bash
npm ci && npm test
```

After changing `docs/openapi-v2.yaml`, run `npm run generate` there. Node is not needed to build or publish the server.

If you use the API v2 translations, [download the texts](docs/en/api-v2.md#download-the-texts) before each build. They are not in the repository:

```bash
dotnet run scripts/sync-translations.cs
```

To publish the server, follow the guide for [IIS](docs/en/install-iis.md) or [Docker](docs/en/install-docker.md).

## License

[MIT](LICENSE)
