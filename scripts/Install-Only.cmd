@echo off
setlocal

set "ROOT=%~dp0.."
for %%I in ("%ROOT%") do set "ROOT=%%~fI"

for /f "usebackq delims=" %%V in (`powershell -NoProfile -ExecutionPolicy Bypass -Command "[xml]$p = Get-Content -Raw '%ROOT%\NvidiaQuickSwapper.csproj'; ($p.Project.PropertyGroup | Where-Object { $_.AppVersion } | Select-Object -First 1).AppVersion"`) do set "APPVERSION=%%V"

set "INSTALLER=%ROOT%\release\installer\LumaShift-Setup-%APPVERSION%.exe"
set "INSTALLDIR=C:\Temp\LumaShiftTest"

if exist "%INSTALLDIR%" rmdir /s /q "%INSTALLDIR%"
start /wait "" "%INSTALLER%" /SP- /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR="%INSTALLDIR%" /TASKS=desktopicon
exit /b %ERRORLEVEL%
