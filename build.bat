@echo off
setlocal
set CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%~dp0bin" mkdir "%~dp0bin"
if exist "%~dp0assets\pursport-background.jpg" copy /Y "%~dp0assets\pursport-background.jpg" "%~dp0bin\pursport-background.jpg" >nul
if exist "%~dp0assets\air-horn-in-gym.mp3" copy /Y "%~dp0assets\air-horn-in-gym.mp3" "%~dp0bin\air-horn-in-gym.mp3" >nul
if exist "%~dp0update-source.txt" copy /Y "%~dp0update-source.txt" "%~dp0bin\update-source.txt" >nul
"%CSC%" /nologo /codepage:65001 /target:winexe /out:"%~dp0bin\Tabolo.exe" ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  /r:"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationCore.dll" ^
  /r:"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" ^
  "%~dp0src\Program.cs" "%~dp0src\MatchState.cs" "%~dp0src\AppSettings.cs" ^
  "%~dp0src\StateCodec.cs" "%~dp0src\NetLink.cs" ^
  "%~dp0src\ScoreboardControl.cs" "%~dp0src\RosterBoardControl.cs" "%~dp0src\PlayersForm.cs" "%~dp0src\ScoreboardForm.cs" "%~dp0src\SirenPlayer.cs" "%~dp0src\VmixScoreServer.cs" "%~dp0src\AppVersion.cs" "%~dp0src\AppUpdate.cs" "%~dp0src\ControlForm.cs"
if errorlevel 1 exit /b 1
"%CSC%" /nologo /codepage:65001 /target:winexe /main:SportTabolo.JudgeProgram /out:"%~dp0bin\Sudya.exe" ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  "%~dp0src\JudgeProgram.cs" "%~dp0src\JudgeForm.cs" "%~dp0src\MatchState.cs" ^
  "%~dp0src\AppSettings.cs" "%~dp0src\StateCodec.cs" "%~dp0src\NetLink.cs" ^
  "%~dp0src\AppVersion.cs" "%~dp0src\AppUpdate.cs"
if errorlevel 1 exit /b 1
echo Built %~dp0bin\Tabolo.exe
echo Built %~dp0bin\Sudya.exe
