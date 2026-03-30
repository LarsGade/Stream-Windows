# IPTV Player (Windows)

En simpel Windows desktop-app til IPTV, hvor du kan:

- Indsætte en M3U URL
- Hente kanallisten
- Dobbeltklikke på en kanal for at starte afspilning

## Krav

- Windows 10/11
- .NET 8 SDK (kun nødvendigt hvis du selv vil bygge `.exe`)

## Kør lokalt (udvikling)

```bash
dotnet restore
dotnet run
```

## Byg en `.exe`

### Hurtig metode (Windows)

Dobbeltklik eller kør i terminal:

```bat
build-exe.bat
```

Når build lykkes, ligger filen her:

`dist/win-x64/IPTVPlayer.exe`

### Manuel metode

```bash
dotnet publish IPTVPlayer.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true -o dist/win-x64
```

## Hvis `.exe` ikke bliver dannet

1. Kontroller at `dotnet` findes:
   ```bash
   dotnet --info
   ```
2. Hvis ikke, installer .NET 8 SDK:
   https://dotnet.microsoft.com/download/dotnet/8.0
3. Kør `build-exe.bat` igen.

## Få en færdig EXE uden lokal build

Der er en GitHub Actions workflow, som bygger en færdig Windows `.exe` og uploader den som artifact:

- Workflow: `.github/workflows/build-windows-exe.yml`
- Artifact navn: `IPTVPlayer-win-x64`

Du kan hente den kompilerede `IPTVPlayer.exe` direkte fra workflow-kørslen.
