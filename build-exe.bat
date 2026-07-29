@echo off
setlocal EnableExtensions

set "PROJECT=IPTVPlayer.csproj"
set "SCRIPT_DIR=%~dp0"
set "PROJECT_PATH=%SCRIPT_DIR%%PROJECT%"
set "OUT_DIR=%SCRIPT_DIR%dist\win-x64"
set "EXE_PATH=%OUT_DIR%\Stream.exe"
set "LEGACY_EXE_PATH=%OUT_DIR%\STREAM.exe"
set "LOG_PATH=%SCRIPT_DIR%build.log"
set "APP_NAME=Stream"
set "RESET_HELPER_PATH=%OUT_DIR%\Fjern alt.bat"

pushd "%SCRIPT_DIR%"
if errorlevel 1 (
  echo ERROR: Kunne ikke skifte til projektmappen: %SCRIPT_DIR%
  exit /b 1
)

echo [1/5] Checking .NET SDK...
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

echo [2/5] Restoring NuGet packages...
dotnet restore "%PROJECT_PATH%" > "%LOG_PATH%" 2>&1
if errorlevel 1 goto :error

echo [3/5] Publishing Windows EXE (folder publish for better LibVLC compatibility)...
tasklist /FI "IMAGENAME eq Stream.exe" 2>nul | find /I "Stream.exe" >nul
if not errorlevel 1 (
  echo Stream koerer og lukkes, saa EXE-filerne kan erstattes...
  taskkill /F /IM "Stream.exe" >nul 2>&1
  if errorlevel 1 (
    echo ERROR: Stream kunne ikke lukkes. Luk appen manuelt og proev igen.
    popd
    exit /b 1
  )
  timeout /t 1 /nobreak >nul
)

if exist "%OUT_DIR%" rmdir /s /q "%OUT_DIR%"
if exist "%OUT_DIR%" (
  echo ERROR: Den gamle output-mappe kunne ikke slettes: %OUT_DIR%
  echo Luk Stream og eventuelle Stifinder-vinduer i mappen, og proev igen.
  popd
  exit /b 1
)

dotnet publish "%PROJECT_PATH%" -c Release -r win-x64 --self-contained true -o "%OUT_DIR%" >> "%LOG_PATH%" 2>&1
if errorlevel 1 goto :error

echo [4/5] Verifying output...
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

echo [5/5] Creating optional reset helper...
(
  echo @echo off
  echo setlocal EnableExtensions
  echo echo Fjerner Stream-genveje og nulstiller appen...
  echo for %%%%F in ^(
  echo   "%%USERPROFILE%%\Desktop\Stream.lnk"
  echo   "%%PUBLIC%%\Desktop\Stream.lnk"
  echo   "%%APPDATA%%\Microsoft\Windows\Start Menu\Programs\Stream.lnk"
  echo   "%%ProgramData%%\Microsoft\Windows\Start Menu\Programs\Stream.lnk"
  echo   "%%APPDATA%%\Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar\Stream.lnk"
  echo ^) do ^(
  echo   if exist "%%%%~F" del /f /q "%%%%~F"
  echo ^)
  echo for %%%%R in ^("%%APPDATA%%" "%%LOCALAPPDATA%%"^) do ^(
  echo   if not "%%%%~R"=="" ^(
  echo     for %%%%D in ^("Stream" "StreetStream" "GadeStream" "GADE Streaming" "Streamy" "IPTVPlayer"^) do ^(
  echo       if exist "%%%%~R\%%%%~D" rmdir /s /q "%%%%~R\%%%%~D"
  echo     ^)
  echo   ^)
  echo ^)
  echo echo Stream er nulstillet, og genveje er fjernet.
  echo pause
) > "%RESET_HELPER_PATH%"
if errorlevel 1 goto :error

echo.
echo OK: EXE er dannet.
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
