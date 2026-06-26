@echo off
setlocal

if "%~1"=="" (
  set /p BRANCH_NAME=Indtast navn til den nye branch: 
) else (
  set "BRANCH_NAME=%~1"
)

if "%BRANCH_NAME%"=="" (
  echo Branch-navn mangler.
  exit /b 1
)

git rev-parse --is-inside-work-tree >nul 2>&1
if errorlevel 1 (
  echo Denne mappe er ikke et Git-repository.
  exit /b 1
)

git show-ref --verify --quiet "refs/heads/%BRANCH_NAME%"
if not errorlevel 1 (
  echo Branchen "%BRANCH_NAME%" findes allerede.
  exit /b 1
)

git checkout -b "%BRANCH_NAME%"
if errorlevel 1 (
  echo Kunne ikke oprette branchen "%BRANCH_NAME%".
  exit /b 1
)

echo Oprettet og skiftet til branch "%BRANCH_NAME%".
