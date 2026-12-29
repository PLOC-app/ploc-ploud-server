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

## Before you start

You need:

- **Outbound internet access.** The server checks every request with `api.PLOC.co`.
- **A public HTTPS address**, reachable from the internet, for example `https://ploud.example.com`. Plain HTTP is not accepted.
- **PLOUD keys**, which we send you by email once that address works. See [Get your keys](docs/en/configuration.md#get-your-keys).

> **Choose your platform with care.** Data created on IIS cannot be read by a Docker installation, or the other way round. See [Moving to another server](docs/en/maintenance.md#moving-to-another-server).

## Build from source

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), then run:

```bash
dotnet test PLOUD.sln
```

## License

[MIT](LICENSE)
