@echo off
setlocal EnableExtensions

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

git check-ref-format --branch "%BRANCH_NAME%" >nul 2>&1
if errorlevel 1 (
  echo Branch-navnet "%BRANCH_NAME%" er ugyldigt.
  echo Brug kun et gyldigt Git-branch-navn, f.eks. feature/min-rettelse.
  exit /b 1
)

git show-ref --verify --quiet "refs/heads/%BRANCH_NAME%"
if not errorlevel 1 (
  echo Branchen "%BRANCH_NAME%" findes allerede lokalt.
  exit /b 1
)

git ls-remote --exit-code --heads origin "%BRANCH_NAME%" >nul 2>&1
if not errorlevel 1 (
  echo Branchen "%BRANCH_NAME%" findes allerede på origin.
  exit /b 1
)

git checkout -b "%BRANCH_NAME%"
if errorlevel 1 (
  echo Kunne ikke oprette branchen "%BRANCH_NAME%".
  exit /b 1
)

git remote get-url origin >nul 2>&1
if errorlevel 1 (
  echo Oprettet og skiftet til branch "%BRANCH_NAME%".
  echo Ingen origin-remote fundet, så branchen er ikke pushed.
  echo Tilføj en remote eller push manuelt før du opretter PR.
  exit /b 0
)

git push -u origin "%BRANCH_NAME%"
if errorlevel 1 (
  echo Branchen blev oprettet lokalt, men kunne ikke pushes til origin.
  echo Push fejlede, så GitHub kan ikke lave PR endnu.
  exit /b 1
)

echo Oprettet, pushed og skiftet til branch "%BRANCH_NAME%".
echo Du kan nu oprette en PR fra denne branch.
