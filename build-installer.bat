@echo off
setlocal
call "%~dp0build-exe.bat"
if errorlevel 1 exit /b 1
set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" (
  echo Inno Setup 6 blev ikke fundet. Installer det fra https://jrsoftware.org/isinfo.php
  exit /b 1
)
"%ISCC%" "%~dp0installer\Stream.iss"
if errorlevel 1 exit /b 1
echo Installer klar: "%~dp0dist\installer\Stream-Setup.exe"
