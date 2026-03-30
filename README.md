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

### Hurtig metode (Windows)

Kør filen:

```bat
build-exe.bat
```

### Manuel metode

```bash
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true
```

Den færdige `.exe` ligger i:

`bin/Release/net8.0-windows/win-x64/publish/IPTVPlayer.exe`

## Få en færdig EXE uden lokal build

Der er tilføjet en GitHub Actions workflow, som bygger en færdig Windows `.exe` og uploader den som artifact:

- Workflow: `.github/workflows/build-windows-exe.yml`
- Artifact navn: `IPTVPlayer-win-x64`

Du kan hente den kompilerede `IPTVPlayer.exe` direkte fra workflow-kørslen.
