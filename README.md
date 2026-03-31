# IPTV Player (Windows)

Windows IPTV app med Xtream credentials og LibVLC.

## Funktioner

- Menulinjen i toppen har én samlet fane: **Indstillinger**
- Under **Indstillinger** findes: Credentials, Refresh, Tilføj favorit, Download, Dark mode og søgning
- Søgning i **Kanaler**, **Film** og **Serier** via søgefelt i menuen
- Dobbeltklik på video for fuldskærm (Esc for at gå tilbage)
- Funktionslinje under afspilleren med:
  - valg af undertekster (film/serier)
  - valg af lydspor
  - pause/play
  - fuld skærm
  - cast til Chromecast (når enhed findes)
- Højreklik på en kanal for at tilføje til favoritter
- Højreklik på film/serie for at downloade
- Favoritter-visning med kanal + EPG, hvor afspilleren vises over kanallisten
- Download af film og serier (serie = første episode)
- Indstillinger gemmes automatisk (credentials, dark mode og favoritter) ved lukning og gendannes ved næste start

## Krav

- Windows 10/11
- .NET 8 SDK (kun nødvendigt hvis du selv vil bygge)

## Byg og kør

Kør denne fil (ikke `build.exe`):

```bat
build-exe.bat
```

`build-exe.bat` skifter selv til projektmappen før build, så den virker selv hvis du starter den fra en anden mappe.

Output:

`dist/win-x64/IPTVPlayer.exe`

> Kør `IPTVPlayer.exe` fra `dist/win-x64` sammen med de øvrige filer i mappen.
