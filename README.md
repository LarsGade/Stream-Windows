# StreetStream (Windows)

Windows streaming-app med Xtream credentials og LibVLC.

## Funktioner

- Menulinjen i toppen har én samlet fane: **Indstillinger**
- Under **Indstillinger** findes: streamingtjenesteopsætning, **TV-Guide** (Tilføj/Redigér/Opdatér), **Opdatér streamingtjeneste**, valg af startfane, Dark mode og Skjul/vis sidebjælke
- Søgning er flyttet ud på fronten i en søgebjælke under menulinjen (kort udgave)
- Mulighed for at vælge startfane: **Kanaler**, **Film**, **Serier** eller **Favoritter**
- Dobbeltklik på video for fuldskærm (Esc for at gå tilbage)
- Funktionslinje under afspilleren med:
  - pause/play
  - fuld skærm
  - cast (vælg casting-enhed ved klik på Cast-knappen)
  - lydstyrke-skyder + mute
  - knap til undertekster (viser muligheder ved klik)
  - knap til lydspor (viser muligheder ved klik)
- Højreklik på en kanal for at tilføje til favoritter
- Højreklik på film/serie for at downloade
- På Favoritter kan man højreklikke og: Omdøb, Se originalt navn, Flyt op, Flyt ned
- På Favoritter afspilles kanal ved enkeltklik (omdøb sker kun via højreklik-menu)
- Favoritter-visning med kanal + TV-Guide, hvor afspilleren vises over kanallisten
- På Favoritter vises én samlet TV-Guide-liste i fuld bredde (ikke opdelt), med programbokse på tidslinjen
- Kanalnavnet vises altid i venstre side, hvor man også kan højreklikke (Omdøb, Se originalt navn, Flyt op/ned, Fjern fra favoritter)
- For hver kanal kan man se programmet nu med tidspunkt + titel
- Den udsendelse der er i gang markeres med mørkegrøn baggrund i TV-Guide
- Favoritter-TV-Guide viser 2 timer tilbage og 8 timer frem (standardvisning centreret ved nu)
- Vandret scrolling sker via scrollbaren i bunden af TV-Guide-området og påvirker ikke kanalisten til venstre
- TV-Guide-links tilføjes separat under **Indstillinger > TV-Guide > Tilføj TV-Guide**, og streamingtjenester kan derefter vælge én eller flere af disse TV-Guides
- Nederst til højre vises teksten: **Udviklet af Lars Gade**
- Download af film og serier (serie = første episode)
- Indstillinger gemmes automatisk (credentials, dark mode, startfane og favoritter) ved lukning og gendannes ved næste start
- Mere dynamisk layout, så kontroller/tekst bedre kan ses i forskellige vinduesstørrelser
- Nederst i **Indstillinger** findes **Søg efter opdateringer**, som kan hente en nyere branch fra GitHub, hvis branchen indeholder en publiceret `StreetStream.exe` i `dist/win-x64`, `publish` eller roden.

## Krav

- Windows 10/11
- .NET 8 SDK (kun nødvendigt hvis du selv vil bygge)

## Byg installer

Kør denne fil for at danne en rigtig Windows setup-fil:

```bat
build-setup.bat
```

Scriptet gør følgende:
1. Kører `dotnet restore`
2. Kører `dotnet publish` til `dist/win-x64`
3. Gemmer den aktuelle git-branch i `dist/win-x64/current-branch.txt`, så appen kan se, hvilken branch installationen kom fra
4. Pakker `dist/win-x64` ind i en selvstændig setup-app
5. Gemmer build-output i `build.log`

Setup-filen er én selvstændig `StreetStream-Setup.exe`. Den starter med sprogvalg (**Dansk** eller **English**), lader brugeren vælge installationsmappe og tilbyder både skrivebordsikon og Startmenu-ikon. Under installationen vises `opstart.png` i installationsvinduet.

Output:

`dist/setup/StreetStream-Setup.exe`

> `build-exe.bat` viderestiller nu til `build-setup.bat`, fordi appen distribueres som setup-fil i stedet for løs EXE.
