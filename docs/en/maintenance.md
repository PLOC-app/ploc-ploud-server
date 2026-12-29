# Maintenance

🌐 **English** | [Français](../fr/maintenance.md)

## What to back up

Always back up these three things:

1. **The data**: cellars and documents.
2. **The encryption key**: without it, the cellars cannot be read, even from a perfect copy of the data.
3. **Your settings**: `.env` (Docker) or `appsettings.Production.json` (IIS). They contain your PLOUD keys.

Keep the backup off the server. Store the encryption key and the settings in a private place, separate from the data: anyone with the key and the data can read your cellars.

## Back up IIS

Stop the pool so that no file changes during the copy, then copy the data:

```powershell
Stop-WebAppPool ploud
while ((Get-WebAppPoolState ploud).Value -ne 'Stopped') { Start-Sleep 1 }
robocopy "C:\inetpub\ploud\data" "D:\Backup\ploud\data" /E
Copy-Item "C:\inetpub\ploud\appsettings.Production.json" "D:\Backup\ploud"
Start-WebAppPool ploud
```

The encryption key is **not in the site folder**. Windows keeps it in the machine's key store, under the name `PLOUD`. Export it once, and again if you ever replace it:

```powershell
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\aspnet_regiis.exe" -px "PLOUD" "D:\Backup\ploud\ploud-key.xml" -pri
```

Check that `ploud-key.xml` exists, move it to a safe place, then delete it from the server.

If access is denied, the key was created by PLOUD itself rather than by an administrator. Do not delete or replace it: [contact us](mailto:lapaire@PLOC.co).

## Restore IIS

[Install PLOUD](install-iis.md) up to step 4 on the new server and put `appsettings.Production.json` back. **Before any sync**, instead of creating a new key, restore the old one and the data:

```powershell
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\aspnet_regiis.exe" -pi "PLOUD" "D:\Backup\ploud\ploud-key.xml" -exp
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\aspnet_regiis.exe" -pa "PLOUD" "IIS AppPool\ploud"
robocopy "D:\Backup\ploud\data" "C:\inetpub\ploud\data" /E
```

All PLOUD sites on the same Windows server share this key. Replacing it for one replaces it for all.

## Back up Docker

From the repository folder:

```bash
docker compose stop
```

```bash
mkdir -p backup && docker compose cp ploud:/app/data backup/ && docker compose cp ploud:/app/config backup/
```

```bash
docker compose start
```

Move the `backup` folder to another machine. The key is in `backup/config/ploud.bin`. It is created when the first cellar is opened, so the folder is empty on a new installation. Copy `.env` as well.

On a Synology NAS, run these commands over SSH, from the project folder, with `sudo` before each `docker`.

## Restore Docker

[Install PLOUD](install-docker.md) up to step 2 on the new machine. Put your `.env` file and the `backup` folder in the repository folder. **Before any sync**, run:

First, [download the texts](api-v2.md#download-the-texts) if you use the API v2 translations.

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

The `chown` command is required: PLOUD does not run as root and could not write to the copied files.

Test your backup this way on a spare machine, not on your live server.

## Update

Make a backup first.

**IIS**

1. Publish the new version as described in [Install on IIS](install-iis.md#2-publish-the-application) and copy it to the server, for example to `C:\Temp\publish`.
2. Install a newer Hosting Bundle if the new version requires one.
3. Replace the application files:

```powershell
Stop-WebAppPool ploud
while ((Get-WebAppPoolState ploud).Value -ne 'Stopped') { Start-Sleep 1 }
robocopy "C:\Temp\publish" "C:\inetpub\ploud" /E
Start-WebAppPool ploud
```

> Never add `/MIR` or `/PURGE` to this command. They would delete `data` and your settings.

**Docker**

```bash
git pull
```

Then [download the texts](api-v2.md#download-the-texts) if you use the API v2 translations.

```bash
docker compose build --pull && docker compose up -d
```

**Synology**

1. Download the new ZIP from GitHub and replace the project files. Keep your `.env` file. Then [download the texts](api-v2.md#download-the-texts) if you use the API v2 translations.
2. In **Container Manager > Project**, stop, build and start the project. Do not use **Clean** or **Delete**.

After any update, open `/v1/status`, then sync a device.

## Moving to another server

| From | To | Possible? |
|---|---|---|
| IIS | IIS | Yes, with the data **and** the encryption key |
| Docker | Docker | Yes, with the `data` **and** `config` folders |
| IIS | Docker, or Docker to IIS | **No** |

Windows and Linux protect the encryption key of each cellar in different ways, so copied data cannot be opened on the other platform, even with the same key. Keep the old server until you have synced your cellar to the new one from your device.

## Troubleshooting

| Problem | What to check |
|---|---|
| IIS error 500.19 or 500.31 | The .NET 10 Hosting Bundle is missing, or was installed before IIS. Install or repair it. |
| IIS error 500.30 | The application failed to start. Look in **Event Viewer > Windows Logs > Application**. |
| `/v1/GrantAccess` returns 400 | The public key or the HMAC key is missing. |
| Sync is refused with `"error": 15` (timestamp) | Correct the clock of the server or the device. |
| Sync is refused with `"error": 10` (token) or `20` (signature) | Check the public key. |
| Sync fails with an HTTP 500 error | Check that the server can reach `https://api.PLOC.co`, then look at the logs. |
| `url` in `/v1/status` starts with `http://` | The reverse proxy does not send `X-Forwarded-Proto: https`. |
| Large uploads fail | Raise the upload size and timeout limits of the reverse proxy. |
| Cellars cannot be opened after a move or restore | The encryption key was not restored, or the application pool cannot read it. |
