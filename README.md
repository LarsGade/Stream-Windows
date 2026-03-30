# IPTV Player (Windows)

Windows IPTV app med Xtream credentials og LibVLC.

## Funktioner

- Xtream playlist-profiler med eget navn (kun listenavn vises i toppen)
- Rediger credentials via **Rediger**
- **Refresh** af aktiv playlist
- Sorteret i faner: **Kanaler**, **Film**, **Serier**
- Fuldskærm på video (hover over videoen og klik ⛶ eller dobbeltklik video)
- Dark mode toggle
- Favoritter (tilføj valgt element)
- Download af film og serier (serier downloader første episode)

## Krav

- Windows 10/11
- .NET 8 SDK (kun nødvendigt hvis du selv vil bygge)

## Byg og kør

```bat
build-exe.bat
```

Output:

`dist/win-x64/IPTVPlayer.exe`

> Kør `IPTVPlayer.exe` fra `dist/win-x64` sammen med de øvrige filer i mappen.
