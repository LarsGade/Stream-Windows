@echo off
setlocal EnableExtensions

set "PROJECT=IPTVPlayer.csproj"
set "SCRIPT_DIR=%~dp0"
set "PROJECT_PATH=%SCRIPT_DIR%%PROJECT%"
set "APP_NAME=StreetStream"
set "START_MENU_SHORTCUT=%APPDATA%\Microsoft\Windows\Start Menu\Programs\%APP_NAME%.lnk"
set "DESKTOP_SHORTCUT=%USERPROFILE%\Desktop\%APP_NAME%.lnk"
set "BUILD_WORK_ROOT=%LOCALAPPDATA%\StreetStream\Build"
if "%LOCALAPPDATA%"=="" set "BUILD_WORK_ROOT=%TEMP%\StreetStream\Build"
set "INTERMEDIATE_DIR=%BUILD_WORK_ROOT%\obj\"
set "BASE_OUTPUT_DIR=%BUILD_WORK_ROOT%\bin\"

pushd "%SCRIPT_DIR%"
if errorlevel 1 (
  echo ERROR: Kunne ikke skifte til projektmappen: %SCRIPT_DIR%
  exit /b 1
)

set "OUT_DIR=%SCRIPT_DIR%dist\win-x64"
set "LOG_PATH=%SCRIPT_DIR%build.log"
set "SCRIPT_WRITE_TEST=%SCRIPT_DIR%.streetstream-write-test.tmp"
> "%SCRIPT_WRITE_TEST%" echo test 2>nul
if errorlevel 1 (
  set "OUT_DIR=%BUILD_WORK_ROOT%\dist\win-x64"
  set "LOG_PATH=%BUILD_WORK_ROOT%\build.log"
  echo INFO: Projektmappen er skrivebeskyttet. Build-output gemmes i: %BUILD_WORK_ROOT%
) else (
  del /f /q "%SCRIPT_WRITE_TEST%" >nul 2>&1
)
if not exist "%BUILD_WORK_ROOT%" (
  mkdir "%BUILD_WORK_ROOT%"
  if errorlevel 1 (
    echo ERROR: Kunne ikke oprette build-mappen: %BUILD_WORK_ROOT%
    popd
    exit /b 1
  )
)
set "EXE_PATH=%OUT_DIR%\StreetStream.exe"
set "LEGACY_EXE_PATH=%OUT_DIR%\STREAM.exe"
set "RESET_HELPER_PATH=%OUT_DIR%\Fjern alt.bat"

echo [1/7] Removing playlists, TV Guides and saved app state before build...
for %%R in ("%APPDATA%" "%LOCALAPPDATA%") do (
  if not "%%~R"=="" (
    for %%D in ("StreetStream" "GadeStream" "GADE Streaming" "Streamy" "IPTVPlayer") do (
      if exist "%%~R\%%~D" (
        rmdir /s /q "%%~R\%%~D"
        if errorlevel 1 (
          echo ERROR: Kunne ikke nulstille appdata: %%~R\%%~D
          popd
          exit /b 1
        )
      )
    )
  )
)

echo [2/7] Checking .NET SDK...
where dotnet >nul 2>&1
if errorlevel 1 (
  echo ERROR: .NET SDK blev ikke fundet.
  echo Installer .NET 8 SDK fra: https://dotnet.microsoft.com/download/dotnet/8.0
  popd
  exit /b 1
)

if not exist "%PROJECT_PATH%" (
  echo ERROR: Projektfil blev ikke fundet: %PROJECT_PATH%
  popd
  pause
  exit /b 1
)

if exist "%LOG_PATH%" del /f /q "%LOG_PATH%"

echo [3/7] Restoring NuGet packages...
dotnet restore "%PROJECT_PATH%" -p:BaseIntermediateOutputPath="%INTERMEDIATE_DIR%" -p:BaseOutputPath="%BASE_OUTPUT_DIR%" > "%LOG_PATH%" 2>&1
if errorlevel 1 goto :error

echo [4/7] Publishing Windows EXE (folder publish for better LibVLC compatibility)...
if exist "%OUT_DIR%" rmdir /s /q "%OUT_DIR%"

dotnet publish "%PROJECT_PATH%" -c Release -r win-x64 --self-contained true -o "%OUT_DIR%" -p:BaseIntermediateOutputPath="%INTERMEDIATE_DIR%" -p:BaseOutputPath="%BASE_OUTPUT_DIR%" >> "%LOG_PATH%" 2>&1
if errorlevel 1 goto :error

echo [5/7] Verifying output...
if not exist "%EXE_PATH%" (
  echo ERROR: EXE blev ikke fundet i output-mappen.
  echo Forventet fil: %EXE_PATH%
  dir "%OUT_DIR%"
  popd
  exit /b 1
)

if not exist "%LEGACY_EXE_PATH%" (
  echo ERROR: Kompatibilitets-EXE blev ikke fundet i output-mappen.
  echo Forventet fil: %LEGACY_EXE_PATH%
  dir "%OUT_DIR%"
  popd
  exit /b 1
)

echo [6/7] Creating Start Menu shortcut and pinning...
powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$ErrorActionPreference = 'Stop';" ^
  "$appName = '%APP_NAME%';" ^
  "$exePath = '%EXE_PATH%';" ^
  "$outDir = '%OUT_DIR%';" ^
  "$startShortcut = '%START_MENU_SHORTCUT%';" ^
  "$desktopShortcut = '%DESKTOP_SHORTCUT%';" ^
  "function New-AppShortcut([string]$shortcutPath) { $dir = Split-Path $shortcutPath; if (!(Test-Path $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }; $wsh = New-Object -ComObject WScript.Shell; $shortcut = $wsh.CreateShortcut($shortcutPath); $shortcut.TargetPath = $exePath; $shortcut.WorkingDirectory = $outDir; $shortcut.IconLocation = $exePath; $shortcut.Description = $appName; $shortcut.Save() }" ^
  "function Invoke-PinVerb([string]$path, [string[]]$verbMatches) { try { $shell = New-Object -ComObject Shell.Application; $folderPath = Split-Path $path; $fileName = Split-Path $path -Leaf; $folder = $shell.Namespace($folderPath); if ($null -eq $folder) { return $false }; $item = $folder.ParseName($fileName); if ($null -eq $item) { return $false }; foreach ($verb in $item.Verbs()) { $verbName = ($verb.Name -replace '&','').Trim(); foreach ($match in $verbMatches) { if ($verbName -like $match) { $verb.DoIt(); Start-Sleep -Milliseconds 500; return $true } } } } catch { }; return $false }" ^
  "New-AppShortcut $startShortcut;" ^
  "New-AppShortcut $desktopShortcut;" ^
  "$startPinned = Invoke-PinVerb $startShortcut @('*Pin to Start*','*Fastgør til Start*','*Fastgør til start*');" ^
  "$taskbarPinned = Invoke-PinVerb $desktopShortcut @('*Pin to taskbar*','*Fastgør til proceslinje*','*Fastgør på proceslinjen*');" ^
  "if (-not $startPinned) { Write-Warning 'Kunne ikke fastgøre StreetStream til Start automatisk på denne Windows-version.' }" ^
  "if (-not $taskbarPinned) { Write-Warning 'Kunne ikke fastgøre StreetStream til proceslinjen automatisk på denne Windows-version.' }"
if errorlevel 1 goto :error

echo [7/7] Creating reset helper...
(
  echo @echo off
  echo setlocal EnableExtensions
  echo echo Fjerner StreetStream-genveje og nulstiller appen...
  echo for %%%%F in ^(
  echo   "%%USERPROFILE%%\Desktop\StreetStream.lnk"
  echo   "%%PUBLIC%%\Desktop\StreetStream.lnk"
  echo   "%%APPDATA%%\Microsoft\Windows\Start Menu\Programs\StreetStream.lnk"
  echo   "%%ProgramData%%\Microsoft\Windows\Start Menu\Programs\StreetStream.lnk"
  echo   "%%APPDATA%%\Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar\StreetStream.lnk"
  echo ^) do ^(
  echo   if exist "%%%%~F" del /f /q "%%%%~F"
  echo ^)
  echo for %%%%R in ^("%%APPDATA%%" "%%LOCALAPPDATA%%"^) do ^(
  echo   if not "%%%%~R"=="" ^(
  echo     for %%%%D in ^("StreetStream" "GadeStream" "GADE Streaming" "Streamy" "IPTVPlayer"^) do ^(
  echo       if exist "%%%%~R\%%%%~D" rmdir /s /q "%%%%~R\%%%%~D"
  echo     ^)
  echo   ^)
  echo ^)
  echo echo StreetStream er nulstillet, og genveje er fjernet.
  echo pause
) > "%RESET_HELPER_PATH%"
if errorlevel 1 goto :error

echo.
echo OK: EXE er dannet.
echo Genvej i Startmenu:
echo %START_MENU_SHORTCUT%
echo Nulstil/fjern alt:
echo %RESET_HELPER_PATH%
echo Kør denne fil:
echo %EXE_PATH%
echo Build log:
echo %LOG_PATH%
popd
exit /b 0

:error
echo Build failed.
echo Se build log:
echo %LOG_PATH%
if exist "%LOG_PATH%" type "%LOG_PATH%"
echo.
echo Hvis du dobbeltklikker scriptet, så kan fejlteksten forsvinde med det samme.
echo Kør i stedet scriptet fra CMD/PowerShell for at se hele fejl-output.
popd
pause
exit /b 1
