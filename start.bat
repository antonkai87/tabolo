@echo off
setlocal
if not exist "%~dp0bin\Tabolo.exe" call "%~dp0build.bat"
if errorlevel 1 exit /b 1
start "" "%~dp0bin\Tabolo.exe"
