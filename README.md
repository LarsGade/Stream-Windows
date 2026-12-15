# Stream til Windows

Stream er en medieafspiller til Windows 10 og 11 (64-bit). Se TV, film og serier, lyt til radio, eller afspil lokale mediefiler.

**[Hent Stream til Windows (ZIP)](https://github.com/LarsGade/Stream-Windows/releases/latest/download/Stream-win-x64.zip)** · [Alle udgivelser](https://github.com/LarsGade/Stream-Windows/releases)

## Kom i gang

1. Hent `Stream-win-x64.zip` via linket ovenfor.
2. Højreklik på ZIP-filen i Stifinder, og vælg **Udpak alle**.
3. Åbn den udpakkede mappe, og dobbeltklik på `Stream.exe`.

Behold hele mappen samlet. Programmet bruger de medfølgende filer til blandt andet afspilning, billeder og kanallogoer. Du behøver hverken installere .NET SDK eller køre `build-exe.bat`.

Hvis du bruger en streamingtjeneste med Xtream, kan du tilføje serveradresse, brugernavn og adgangskode under **Indstillinger**. TV-guide-links tilføjes separat og kan knyttes til en eller flere tjenester.

## Radio og stationslogoer

Når du lytter til radio, viser afspilleren stationens logo centreret på sort baggrund. Under logoet står eksempelvis **Afspiller nu: DR P2**. Hvis stationen mangler et logo, viser afspilleren det almindelige radiobillede.

Radiofavoritter vises med firkantede logoer. TV-logoer beholder deres runde form. Du kan skjule logoerne i radiolisten og stadig se den aktuelle stations logo i afspilleren.

Der følger firkantede logoer med til DR P1, P2, P3, P4, P5, P6, P8 Jazz, Radio4 og r8dio. Hvis du vil tilføje et logo, kan du lægge det i mappen `Kanallogoer` ved siden af `Stream.exe`. Brug stationens navn efterfulgt af `-firkantet.png`, fx `Min Radio-firkantet.png`. Stream bruger det lokale firkantede logo først.

## Flere funktioner

- **TV og favoritter** – Søg efter kanaler, og højreklik for at føje dem til en af fire favoritlister. Du kan omdøbe, flytte og fjerne favoritter.
- **TV-guide** – Se, hvad der vises nu, og rul gennem programmerne fra to timer tilbage til otte timer frem.
- **Film og serier** – Søg i udvalget, og højreklik for at se downloadmuligheder.
- **Afspilning** – Justér lydstyrken, vælg lydspor og undertekster, eller cast til en anden enhed. Dobbeltklik på videoen for fuld skærm, og tryk på Esc for at afslutte fuld skærm.
- **Tilpasning** – Vælg startfane, skift mellem lyst og mørkt tema, og vis eller skjul sidebjælken.

## Byg selv på Windows

Installér .NET 8 SDK, og kør `build-exe.bat` i projektmappen. Scriptet henter afhængighederne og bygger appen med LibVLC. Start `dist\win-x64\Stream.exe` fra den færdige mappe. Hvis noget fejler, kan du se detaljerne i `build.log`.

Det lokale script opretter også `Fjern alt.bat` i outputmappen. Brug kun denne fil, hvis du vil nulstille gemte playlister, TV-guider og indstillinger.

[GitHub Actions](https://github.com/LarsGade/Stream-Windows/actions/workflows/build-windows-exe.yml) bygger Windows-pakken automatisk. Ved en vellykket kørsel på `main` udgives `Stream-win-x64.zip` på GitHub Releases.

## Opret ny branch

Angiv branch-navnet som argument til scriptet.

```bat
create-branch.bat feature/min-nye-branch
```

Hvis du ikke angiver et navn, spørger scriptet efter branch-navnet. Scriptet validerer branch-navnet, afviser navne der allerede findes lokalt eller på `origin`, opretter branchen og pusher den med upstream, så den kan bruges til en PR i GitHub.
