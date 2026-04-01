@echo off
setlocal EnableExtensions

set "PROJECT=IPTVPlayer.csproj"
set "SCRIPT_DIR=%~dp0"
set "PROJECT_PATH=%SCRIPT_DIR%%PROJECT%"
set "OUT_DIR=%SCRIPT_DIR%dist\win-x64"
set "EXE_PATH=%OUT_DIR%\IPTVPlayer.exe"
set "YT_DLP_LOCAL=%SCRIPT_DIR%tools\yt-dlp.exe"
set "YT_DLP_OUT=%OUT_DIR%\yt-dlp.exe"
set "YT_DLP_URL=https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe"
set "LOG_PATH=%SCRIPT_DIR%build.log"

pushd "%SCRIPT_DIR%"
if errorlevel 1 (
  echo ERROR: Kunne ikke skifte til projektmappen: %SCRIPT_DIR%
  exit /b 1
)

echo [1/3] Checking .NET SDK...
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

echo [2/4] Restoring NuGet packages...
dotnet restore "%PROJECT_PATH%" > "%LOG_PATH%" 2>&1
if errorlevel 1 goto :error

echo [3/4] Publishing Windows EXE (folder publish for better LibVLC compatibility)...
if exist "%OUT_DIR%" rmdir /s /q "%OUT_DIR%"

dotnet publish "%PROJECT_PATH%" -c Release -r win-x64 --self-contained true -o "%OUT_DIR%" >> "%LOG_PATH%" 2>&1
if errorlevel 1 goto :error

echo [4/4] Verifying output...
if not exist "%EXE_PATH%" (
  echo ERROR: EXE blev ikke fundet i output-mappen.
  echo Forventet fil: %EXE_PATH%
  dir "%OUT_DIR%"
  popd
  exit /b 1
)

echo [5/5] Ensuring yt-dlp.exe exists for Webvideo download...
if exist "%YT_DLP_LOCAL%" (
  copy /y "%YT_DLP_LOCAL%" "%YT_DLP_OUT%" >nul
) else (
  echo Henter yt-dlp.exe fra:
  echo %YT_DLP_URL%
  powershell -NoProfile -ExecutionPolicy Bypass -Command "try { Invoke-WebRequest -Uri '%YT_DLP_URL%' -OutFile '%YT_DLP_OUT%' -UseBasicParsing -ErrorAction Stop } catch { exit 1 }" >> "%LOG_PATH%" 2>&1
  if errorlevel 1 (
    echo WARNING: Kunne ikke hente yt-dlp.exe automatisk.
    echo Webvideo-download virker foerst, naar yt-dlp.exe ligger i: %OUT_DIR%
  )
)

echo.
echo OK: EXE er dannet.
echo Kør denne fil:
echo %EXE_PATH%
if exist "%YT_DLP_OUT%" (
  echo yt-dlp: %YT_DLP_OUT%
)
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
