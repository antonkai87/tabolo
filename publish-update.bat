@echo off
setlocal
cd /d "%~dp0"
call "%~dp0build.bat"
if errorlevel 1 exit /b 1

for /f "tokens=2 delims==" %%V in ('findstr /C:"Current =" "%~dp0src\AppVersion.cs"') do set VER=%%V
set VER=%VER: =%
set VER=%VER:"=%
set VER=%VER:;=%
if "%VER%"=="" (
  echo Не удалось прочитать версию из src\AppVersion.cs
  exit /b 1
)

set REPO=
for /f "usebackq tokens=* delims=" %%L in ("%~dp0update-source.txt") do (
  if not defined REPO (
    echo %%L | findstr /B /C:"#" >nul
    if errorlevel 1 if not "%%L"=="" set REPO=%%L
  )
)
if "%REPO%"=="" (
  echo В update-source.txt не указан репозиторий GitHub.
  exit /b 1
)

where gh >nul 2>nul
if errorlevel 1 (
  echo GitHub CLI не найден. Установите gh и выполните gh auth login.
  exit /b 1
)

gh release create "v%VER%" "%~dp0bin\Tabolo.exe" "%~dp0bin\Sudya.exe" "%~dp0bin\pursport-background.jpg" "%~dp0bin\air-horn-in-gym.mp3" "%~dp0update-source.txt" --repo "%REPO%" --title "Версия %VER%" --notes "Обновление спортивного табло и судейского пульта."
if errorlevel 1 exit /b 1
echo Опубликовано обновление v%VER% в %REPO%
