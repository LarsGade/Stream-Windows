@echo off
setlocal EnableExtensions

set "PROJECT=IPTVPlayer.csproj"
set "SCRIPT_DIR=%~dp0"
set "PROJECT_PATH=%SCRIPT_DIR%%PROJECT%"
set "OUT_DIR=%SCRIPT_DIR%dist\win-x64"
set "EXE_PATH=%OUT_DIR%\GADE Streaming.exe"
set "LEGACY_EXE_PATH=%OUT_DIR%\STREAM.exe"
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

if not exist "%LEGACY_EXE_PATH%" (
  echo ERROR: Kompatibilitets-EXE blev ikke fundet i output-mappen.
  echo Forventet fil: %LEGACY_EXE_PATH%
  dir "%OUT_DIR%"
  popd
  exit /b 1
)

echo.
echo OK: EXE er dannet.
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
