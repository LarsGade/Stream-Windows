# IPTV Player (Windows)

En simpel Windows desktop-app til IPTV, hvor du kan:

- Indtaste Xtream server URL
- Indtaste Xtream username + password
- Hente live-kanaler
- Dobbeltklikke på en kanal for at starte afspilning

## Krav

- Windows 10/11
- .NET 8 SDK (kun nødvendigt hvis du selv vil bygge)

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

> Vigtigt: Dette er en **folder publish** (ikke single-file), fordi det er mere stabilt med LibVLC på Windows. Kør altid `IPTVPlayer.exe` direkte fra `dist/win-x64` sammen med de øvrige filer i samme mappe.

### Manuel metode

```bash
dotnet publish IPTVPlayer.csproj -c Release -r win-x64 --self-contained true -o dist/win-x64
```

## Få en færdig EXE uden lokal build

Der er en GitHub Actions workflow, som bygger en færdig Windows publish-mappe og uploader den som artifact:

- Workflow: `.github/workflows/build-windows-exe.yml`
- Artifact navn: `IPTVPlayer-win-x64`

Download artifact og kør `IPTVPlayer.exe` fra den udpakkede mappe.
