# Install PLOUD on IIS

🌐 **English** | [Français](../fr/install-iis.md)

This guide installs PLOUD as a website on Windows Server with IIS. The examples use:

- Site and application pool: `ploud`
- Folder: `C:\inetpub\ploud`
- Address: `ploud.example.com`

Run the commands for the server in **Windows PowerShell, as administrator**.

## 1. Install the prerequisites

1. Install IIS from **Server Manager > Add Roles and Features > Web Server (IIS)**.
2. Install the **ASP.NET Core 10 Hosting Bundle** from the [.NET 10 download page](https://dotnet.microsoft.com/download/dotnet/10.0). Install it after IIS, or IIS will not find it. The installer can restart IIS and briefly interrupt other sites.

## 2. Publish the application

On a computer with the .NET 10 SDK, from the root of this repository:

First, [download the texts](api-v2.md#download-the-texts) if you use the API v2 translations.

```powershell
dotnet publish Ploc.Ploud.Api/Ploc.Ploud.Api.csproj -c Release -r win-x64 --self-contained false -o publish
```

Copy the contents of `publish` to `C:\inetpub\ploud` on the server.

## 3. Create the site

1. In **IIS Manager**, create an application pool named `ploud`. Set **.NET CLR version** to **No Managed Code**.
2. Create a website named `ploud` with that pool and the folder `C:\inetpub\ploud`.
3. Add an **https** binding for `ploud.example.com` and select its certificate. If you do not have one, a tool such as [win-acme](https://www.win-acme.com/) can get a free Let's Encrypt certificate.

Do not share the pool with another site: each PLOUD site needs its own.

## 4. Create the data folder

Cellars are stored in the `data` folder. The application pool must be able to write to it:

```powershell
New-Item -ItemType Directory -Force "C:\inetpub\ploud\data"
icacls "C:\inetpub\ploud\data" /grant "IIS AppPool\ploud:(OI)(CI)M"
```

## 5. Create the encryption key

Create the key yourself, **before the first sync**, so that administrators can back it up:

```powershell
$regiis = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\aspnet_regiis.exe"
& $regiis -pc "PLOUD" -size 2048 -exp
& $regiis -pa "PLOUD" "IIS AppPool\ploud"
```

If another PLOUD site already runs on this server, skip the `-pc` line: the key is shared, and only the new pool needs access to it.

Do not rename the pool afterwards. Its access to the key and to `data` is tied to its name.

## 6. Check the installation

From outside your network, open `https://ploud.example.com/v1/status`. You should see `"status":"success"` and a `url` starting with `https://`.

If you get an error, see [Troubleshooting](maintenance.md#troubleshooting).

## 7. Add your PLOUD keys

Once the public address works, [request your keys by email](configuration.md#get-your-keys).

When you receive them, create `C:\inetpub\ploud\appsettings.Production.json`:

```json
{
  "Ploud": {
    "PublicKey": "your-public-key",
    "PrivateKey": "your-private-key",
    "HmacKey": "your-hmac-key"
  }
}
```

Use this file rather than `appsettings.json`, which is replaced at each update. Then recycle the pool:

```powershell
Restart-WebAppPool ploud
```

## Next steps

1. [Connect PLOC to your server](configuration.md#connect-ploc).
2. [Set up backups](maintenance.md#back-up-iis), including the encryption key.
