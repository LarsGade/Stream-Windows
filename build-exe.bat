@echo off
setlocal

echo Building IPTVPlayer.exe for Windows x64...
dotnet restore
if errorlevel 1 goto :error

dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true
if errorlevel 1 goto :error

echo.
echo Done!
echo EXE path:
echo %~dp0bin\Release\net8.0-windows\win-x64\publish\IPTVPlayer.exe
exit /b 0

:error
echo Build failed.
exit /b 1
