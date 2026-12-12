@echo off
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe

"%CSC%" /nologo /optimize+ /target:winexe /platform:anycpu /win32icon:app.ico /out:TaskbarTimer.exe ^
  /reference:System.dll ^
  /reference:System.Drawing.dll ^
  /reference:System.Windows.Forms.dll ^
  /reference:System.Xml.dll ^
  Program.cs AppConfig.cs TimerEngine.cs MainForm.cs SettingsForm.cs

if errorlevel 1 (
  echo Build failed.
  exit /b 1
)

echo Built: %~dp0TaskbarTimer.exe
endlocal
