@echo off
cd /d "%~dp0"
if not exist build mkdir build
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /win32icon:assets\app.ico /resource:assets\app.ico,app.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:build\KlikKeyboard.exe src\KlikKeyboard.cs
if errorlevel 1 (echo Build failed. & pause & exit /b 1)
set "MAKENSIS="
where makensis >nul 2>nul && set "MAKENSIS=makensis"
if not defined MAKENSIS if exist "%ProgramFiles(x86)%\NSIS\makensis.exe" set "MAKENSIS=%ProgramFiles(x86)%\NSIS\makensis.exe"
if not defined MAKENSIS if exist "%ProgramFiles%\NSIS\makensis.exe" set "MAKENSIS=%ProgramFiles%\NSIS\makensis.exe"
if not defined MAKENSIS (
  echo NSIS was not found. The executable was built; installer creation was skipped.
) else (
  "%MAKENSIS%" installer\setup.nsi
  if errorlevel 1 (echo Installer creation failed. & pause & exit /b 1)
)
echo Done. Build outputs are in the build folder.
pause
