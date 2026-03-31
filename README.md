# IPTV Player (Windows)

Windows IPTV app med Xtream credentials og LibVLC.

## Funktioner

- Alle handlinger ligger i en menulinje i toppen (VLC-stil)
- Xtream credentials redigeres via **Credentials**
- **Refresh**, **Tilføj favorit**, **Download**, **Dark mode** i topmenu
- Søgning i **Kanaler**, **Film** og **Serier** via søgefelt i menuen
- Dobbeltklik på video for fuldskærm (Esc for at gå tilbage)
- Højreklik på en kanal for at tilføje til favoritter
- Højreklik på film/serie for at downloade
- Favoritter-visning med kanal + EPG, hvor afspilleren vises over kanallisten
- Download af film og serier (serie = første episode)
- Indstillinger gemmes automatisk (credentials, dark mode og favoritter) ved lukning og gendannes ved næste start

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
