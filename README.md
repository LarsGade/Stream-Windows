# IPTV Player (Windows)

Windows IPTV app med Xtream credentials og LibVLC.

## Funktioner

- Menulinjen i toppen har én samlet fane: **Indstillinger**
- Under **Indstillinger** findes: Credentials, **Refresh playliste** (Refresh nu / Refresh hver 24 timer), **Refresh EPG** (Refresh nu / Refresh hver 24 timer), valg af startfane, Dark mode og Skjul/vis sidebjælke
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
- På Favoritter kan man højreklikke og: Omdøb, Flyt op, Flyt ned
- På Favoritter afspilles kanal ved enkeltklik (omdøb sker kun via højreklik-menu)
- Favoritter-visning med kanal + EPG, hvor afspilleren vises over kanallisten
- På Favoritter vises én samlet EPG-liste i fuld bredde (ikke opdelt), med programbokse på tidslinjen
- Kanalnavnet vises altid i venstre side, hvor man også kan højreklikke (Omdøb, Flyt op/ned, Fjern fra favoritter)
- For hver kanal kan man se programmet nu med tidspunkt + titel
- Den udsendelse der er i gang markeres med mørkegrøn baggrund i EPG
- Favoritter-EPG viser 2 timer tilbage og 8 timer frem (standardvisning centreret ved nu)
- Vandret scrolling sker via scrollbaren i bunden af EPG-området og påvirker ikke kanalisten til venstre
- Credentials-dialogen har nu også **EPG URL (valgfri)**; EPG indlæses og refreshes fra denne URL
- Nederst til højre vises teksten: **Udviklet af Lars Gade**
- Download af film og serier (serie = første episode)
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
4. Verificerer at `dist/win-x64/IPTVPlayer.exe` findes
5. Gemmer build-output i `build.log`

Hvis build fejler, stopper scriptet og viser fejl + `pause`, så du kan læse fejlen. Se også `build.log`.

Output:

`dist/win-x64/IPTVPlayer.exe`

> Kør `IPTVPlayer.exe` fra `dist/win-x64` sammen med de øvrige filer i mappen.

## Android APK (ny)

Der er nu tilføjet et Android-projekt i `AndroidApp/` baseret på .NET MAUI (`net8.0-android`).

### Hvad Android-versionen kan

- Log ind med Xtream server URL, brugernavn og password
- Hente live-kanaler, film og serier fra Xtream API
- Afspille live-kanaler og film direkte i appen
- Åbne første episode for en serie og afspille den
- Gemme credentials lokalt på telefonen

### Byg APK

Forudsætninger:
- .NET 8 SDK
- .NET MAUI workload (`dotnet workload install maui`)
- Android SDK (installeres typisk via Visual Studio eller command line tools)

Kommando:

```bash
dotnet publish AndroidApp/IPTVPlayer.Android.csproj -f net8.0-android -c Release
```

Eller via script:

```bash
./build-android-apk.sh Release
```

Typisk output-sti (kan variere):

`AndroidApp/bin/Release/net8.0-android/publish/`

### Installer på Android-telefon (sideload)

1. Aktivér **Udviklerindstillinger** og **USB-fejlfinding** på telefonen.
2. Forbind telefonen via USB.
3. Installer APK med ADB:

```bash
adb install -r AndroidApp/bin/Release/net8.0-android/publish/com.larsgade.iptvplayer-Signed.apk
```

Hvis filnavnet er anderledes, find den først:

```bash
find AndroidApp/bin -name "*.apk"
```

> Bemærk: Release-installation uden for egen enhed kan kræve korrekt signering/keystore.

### Færdig APK via GitHub Actions (anbefalet)

Der er tilføjet en workflow-fil: `.github/workflows/android-apk.yml`, som bygger en **installérbar signed Debug APK** og uploader den som artifact.

Sådan får du APK'en:

1. Gå til repository på GitHub → **Actions**.
2. Vælg workflow **Build Android APK**.
3. Klik **Run workflow**.
4. Når jobbet er færdigt, download artifact: **IPTVPlayer-Android-APK**.
5. Overfør APK'en til telefonen og installer (tillad installation fra ukendte kilder hvis nødvendigt).
