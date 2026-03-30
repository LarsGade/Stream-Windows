# IPTV Player (Windows)

En simpel Windows desktop-app til IPTV, hvor du kan:

- Indsætte en M3U URL
- Hente kanallisten
- Dobbeltklikke på en kanal for at starte afspilning

## Krav

- .NET 8 SDK
- Windows (for kørsel af appen)

## Kør lokalt

```bash
dotnet restore
dotnet run
```

## Byg en `.exe`

Byg self-contained Windows x64 udgave:

```bash
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

Den færdige `.exe` ligger i:

`bin/Release/net8.0-windows/win-x64/publish/IPTVPlayer.exe`
