# Stream (Windows)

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
- Real Debrid-integration med nøglekontrol, OpenSubtitles og valg af Torrentio, Comet, MediaFusion og Stremthru Torz under **Indstillinger > Debrid**
- **Alle film** og **Alle serier** åbner altid en tom, samlet søgning i streamingtjenester og Debrid med en særskilt Søg-knap; hvert Debrid-resultat viser kvalitet og scraper, når kilder vises
- Film- og seriesøgninger udføres kun med **Søg**-knappen eller Enter og starter ikke automatisk, mens der skrives
- Debrid-filmresultater sorteres efter flest seeders og afspilles direkte fra filmlisten uden et ekstra resultatvindue
- Alle serier åbner titel → sæsoner → episoder i Serier-listen; for Debrid vises scraper-resultaterne også i listen, når en episode åbnes
- Debrid-episodestreams vises på én linje som `Titel (kvalitet)` med valgfrit scraper-navn; episode-rækker bruger Åbn-knappen, og Hjem/Tilbage følger Debrid-hierarkiet
- Undertekstmenuen viser både videoens egne spor og OpenSubtitles og kan scrolle ved mange resultater; valg via Episoder åbner Debrid-scraperresultaterne i Serier-listen
- Indstillinger gemmes automatisk (credentials, dark mode, startfane og favoritter) ved lukning og gendannes ved næste start
- Mere dynamisk layout, så kontroller/tekst bedre kan ses i forskellige vinduesstørrelser

## Krav

- Windows 10/11
- .NET 8 SDK (kun nødvendigt hvis du selv vil bygge)

## Byg og kør

Kør denne fil (ikke `build.exe`):

```bat
build-exe.bat
```

Scriptet gør nu følgende:
1. Finder projektmappen automatisk
2. Kører `dotnet restore`
3. Kører `dotnet publish`
4. Verificerer at `dist/win-x64/Stream.exe` og CI-kompatibilitetskopien `dist/win-x64/STREAM.exe` findes
5. Opretter en valgfri nulstillingshjælper i `dist/win-x64/Fjern alt.bat`
6. Gemmer build-output i `build.log`

Build-scriptet sletter ikke længere automatisk gemte playlister, TV-Guides eller app-indstillinger. Brug kun `Fjern alt.bat`, hvis du selv vil nulstille appen efter build.

Hvis build fejler, stopper scriptet og viser fejl + `pause`, så du kan læse fejlen. Se også `build.log`.

Output:

`dist/win-x64/Stream.exe`

> Kør `Stream.exe` fra `dist/win-x64` sammen med de øvrige filer i mappen. `STREAM.exe` oprettes også som kompatibilitetskopi til eksisterende build/deployment-checks.

## Opret ny branch

Kør scriptet med branch-navnet som argument:

```bat
create-branch.bat feature/min-nye-branch
```

Hvis du ikke angiver et navn, spørger scriptet efter branch-navnet. Scriptet validerer branch-navnet, afviser navne der allerede findes lokalt eller på `origin`, opretter branchen og pusher den med upstream, så den kan bruges til en PR i GitHub.
