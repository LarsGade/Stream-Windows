@echo off
setlocal EnableExtensions

set "PROJECT=IPTVPlayer.csproj"
set "INSTALLER_PROJECT=Installer\StreetStream.Installer.csproj"
set "SCRIPT_DIR=%~dp0"
set "PROJECT_PATH=%SCRIPT_DIR%%PROJECT%"
set "INSTALLER_PROJECT_PATH=%SCRIPT_DIR%%INSTALLER_PROJECT%"
set "OUT_DIR=%SCRIPT_DIR%dist\win-x64"
set "SETUP_DIR=%SCRIPT_DIR%dist\setup"
set "SETUP_EXE=%SETUP_DIR%\StreetStream-Setup.exe"
set "PAYLOAD_DIR=%SCRIPT_DIR%Installer\payload"
set "PAYLOAD_ZIP=%PAYLOAD_DIR%\StreetStreamPayload.zip"
set "LOG_PATH=%SCRIPT_DIR%build.log"
set "BRANCH_FILE=%OUT_DIR%\current-branch.txt"

pushd "%SCRIPT_DIR%" || exit /b 1

where dotnet >nul 2>&1 || (
  echo ERROR: .NET 8 SDK blev ikke fundet.
  exit /b 1
)

if not exist "%PROJECT_PATH%" (
  echo ERROR: Projektfil blev ikke fundet: %PROJECT_PATH%
  exit /b 1
)

if not exist "%INSTALLER_PROJECT_PATH%" (
  echo ERROR: Installer-projekt blev ikke fundet: %INSTALLER_PROJECT_PATH%
  exit /b 1
)

if exist "%LOG_PATH%" del /f /q "%LOG_PATH%"
if exist "%OUT_DIR%" rmdir /s /q "%OUT_DIR%"
if exist "%SETUP_DIR%" rmdir /s /q "%SETUP_DIR%"
if exist "%PAYLOAD_DIR%" rmdir /s /q "%PAYLOAD_DIR%"
mkdir "%PAYLOAD_DIR%"

echo [1/5] Restoring NuGet packages...
dotnet restore "%PROJECT_PATH%" > "%LOG_PATH%" 2>&1 || goto :error
dotnet restore "%INSTALLER_PROJECT_PATH%" >> "%LOG_PATH%" 2>&1 || goto :error

echo [2/5] Publishing app files...
dotnet publish "%PROJECT_PATH%" -c Release -r win-x64 --self-contained true -o "%OUT_DIR%" >> "%LOG_PATH%" 2>&1 || goto :error

for /f "delims=" %%B in ('git branch --show-current 2^>nul') do set "CURRENT_BRANCH=%%B"
if "%CURRENT_BRANCH%"=="" set "CURRENT_BRANCH=main"
echo %CURRENT_BRANCH%> "%BRANCH_FILE%"

echo [3/5] Creating embedded installer payload...
powershell -NoProfile -ExecutionPolicy Bypass -Command "Compress-Archive -Path '%OUT_DIR%\*' -DestinationPath '%PAYLOAD_ZIP%' -Force" >> "%LOG_PATH%" 2>&1 || goto :error
if not exist "%PAYLOAD_ZIP%" (
  echo ERROR: Payload ZIP blev ikke dannet: %PAYLOAD_ZIP%
  exit /b 1
)

echo [4/5] Building standalone setup file...
dotnet publish "%INSTALLER_PROJECT_PATH%" -c Release -r win-x64 --self-contained true -o "%SETUP_DIR%" >> "%LOG_PATH%" 2>&1 || goto :error

echo [5/5] Verifying setup file...
if not exist "%SETUP_EXE%" (
  echo ERROR: Setup-filen blev ikke dannet: %SETUP_EXE%
  dir "%SETUP_DIR%"
  exit /b 1
)

echo OK: Setup-filen er klar:
echo %SETUP_EXE%
popd
exit /b 0

:error
echo Build failed. Se build log: %LOG_PATH%
if exist "%LOG_PATH%" type "%LOG_PATH%"
popd
exit /b 1
