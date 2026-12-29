@echo off
setlocal
if not exist "%~dp0bin\Sudya.exe" call "%~dp0build.bat"
if errorlevel 1 exit /b 1
start "" "%~dp0bin\Sudya.exe"
