@echo off
setlocal EnableExtensions

set "PROJECT=IPTVPlayer.csproj"
set "SCRIPT_DIR=%~dp0"
set "OUT_DIR=%SCRIPT_DIR%dist\win-x64"
set "EXE_PATH=%OUT_DIR%\IPTVPlayer.exe"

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

echo [2/3] Publishing Windows EXE (folder publish for better LibVLC compatibility)...
if exist "%OUT_DIR%" rmdir /s /q "%OUT_DIR%"

dotnet publish "%PROJECT%" -c Release -r win-x64 --self-contained true -o "%OUT_DIR%"
if errorlevel 1 goto :error

echo [3/3] Verifying output...
if not exist "%EXE_PATH%" (
  echo ERROR: EXE blev ikke fundet i output-mappen.
  echo Forventet fil: %EXE_PATH%
  dir "%OUT_DIR%"
  popd
  exit /b 1
)

echo.
echo OK: EXE er dannet.
echo Kør denne fil:
echo %EXE_PATH%
popd
exit /b 0

:error
echo Build failed.
popd
exit /b 1
