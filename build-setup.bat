@echo off
setlocal EnableExtensions

set "PROJECT=IPTVPlayer.csproj"
set "SCRIPT_DIR=%~dp0"
set "PROJECT_PATH=%SCRIPT_DIR%%PROJECT%"
set "OUT_DIR=%SCRIPT_DIR%dist\win-x64"
set "SETUP_SCRIPT=%SCRIPT_DIR%StreetStreamSetup.iss"
set "SETUP_EXE=%SCRIPT_DIR%dist\setup\StreetStream-Setup.exe"
set "LOG_PATH=%SCRIPT_DIR%build.log"
set "BRANCH_FILE=%OUT_DIR%\current-branch.txt"
set "INSTALLER_ASSETS=%SCRIPT_DIR%dist\installer-assets"
set "INSTALLER_SPLASH=%INSTALLER_ASSETS%\opstart-installer.bmp"

pushd "%SCRIPT_DIR%" || exit /b 1

where dotnet >nul 2>&1 || (
  echo ERROR: .NET 8 SDK blev ikke fundet.
  exit /b 1
)

if not exist "%PROJECT_PATH%" (
  echo ERROR: Projektfil blev ikke fundet: %PROJECT_PATH%
  exit /b 1
)

if exist "%LOG_PATH%" del /f /q "%LOG_PATH%"
if exist "%OUT_DIR%" rmdir /s /q "%OUT_DIR%"

echo [1/5] Restoring NuGet packages...
dotnet restore "%PROJECT_PATH%" > "%LOG_PATH%" 2>&1 || goto :error

echo [2/5] Publishing app files...
dotnet publish "%PROJECT_PATH%" -c Release -r win-x64 --self-contained true -o "%OUT_DIR%" >> "%LOG_PATH%" 2>&1 || goto :error

for /f "delims=" %%B in ('git branch --show-current 2^>nul') do set "CURRENT_BRANCH=%%B"
if "%CURRENT_BRANCH%"=="" set "CURRENT_BRANCH=main"
echo %CURRENT_BRANCH%> "%BRANCH_FILE%"

echo [3/5] Preparing installer splash image...
if exist "%INSTALLER_ASSETS%" rmdir /s /q "%INSTALLER_ASSETS%"
mkdir "%INSTALLER_ASSETS%"
if exist "%SCRIPT_DIR%opstart.png" (
  powershell -NoProfile -ExecutionPolicy Bypass -Command "Add-Type -AssemblyName System.Drawing; $img=[System.Drawing.Image]::FromFile('%SCRIPT_DIR%opstart.png'); try { $img.Save('%INSTALLER_SPLASH%', [System.Drawing.Imaging.ImageFormat]::Bmp) } finally { $img.Dispose() }" >> "%LOG_PATH%" 2>&1 || goto :error
) else (
  powershell -NoProfile -ExecutionPolicy Bypass -Command "Add-Type -AssemblyName System.Drawing; $bmp=New-Object System.Drawing.Bitmap 164,314; try { $g=[System.Drawing.Graphics]::FromImage($bmp); $g.Clear([System.Drawing.Color]::FromArgb(32,32,32)); $g.Dispose(); $bmp.Save('%INSTALLER_SPLASH%', [System.Drawing.Imaging.ImageFormat]::Bmp) } finally { $bmp.Dispose() }" >> "%LOG_PATH%" 2>&1 || goto :error
)

echo [4/5] Locating Inno Setup compiler...
set "ISCC="
for %%P in ("%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" "%ProgramFiles%\Inno Setup 6\ISCC.exe") do (
  if exist "%%~P" set "ISCC=%%~P"
)
if "%ISCC%"=="" (
  where iscc >nul 2>&1 && set "ISCC=iscc"
)
if "%ISCC%"=="" (
  echo ERROR: Inno Setup 6 blev ikke fundet. Installer det fra https://jrsoftware.org/isinfo.php
  exit /b 1
)

echo [5/5] Building setup installer...
"%ISCC%" "%SETUP_SCRIPT%" >> "%LOG_PATH%" 2>&1 || goto :error

if not exist "%SETUP_EXE%" (
  echo ERROR: Setup-filen blev ikke dannet: %SETUP_EXE%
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
