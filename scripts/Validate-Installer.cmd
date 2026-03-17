@echo off
setlocal

set "ROOT=%~dp0.."
for %%I in ("%ROOT%") do set "ROOT=%%~fI"

for /f "usebackq delims=" %%V in (`powershell -NoProfile -ExecutionPolicy Bypass -Command "[xml]$p = Get-Content -Raw '%ROOT%\NvidiaQuickSwapper.csproj'; ($p.Project.PropertyGroup | Where-Object { $_.AppVersion } | Select-Object -First 1).AppVersion"`) do set "APPVERSION=%%V"

set "INSTALLER=%ROOT%\release\installer\LumaShift-Setup-%APPVERSION%.exe"
set "INSTALLDIR=C:\Temp\LumaShiftTest"
set "DESKTOPLINK=%USERPROFILE%\Desktop\LumaShift.lnk"
set "STARTMENULINK=%APPDATA%\Microsoft\Windows\Start Menu\Programs\LumaShift.lnk"
set "ARPKEY=HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\{7E4A8682-B50E-4B61-B769-408A5150604C}_is1"
if not exist "%INSTALLER%" set "ARPKEY=HKLM\Software\Microsoft\Windows\CurrentVersion\Uninstall\{7E4A8682-B50E-4B61-B769-408A5150604C}_is1"

echo [install]
if exist "%INSTALLDIR%" rmdir /s /q "%INSTALLDIR%"
if exist "%DESKTOPLINK%" del /f /q "%DESKTOPLINK%"
if exist "%STARTMENULINK%" del /f /q "%STARTMENULINK%"

"%INSTALLER%" /SP- /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR="%INSTALLDIR%" /TASKS=desktopicon
if errorlevel 1 (
  echo INSTALL_EXIT=%ERRORLEVEL%
  exit /b %ERRORLEVEL%
)

echo INSTALLDIR_EXISTS=
if exist "%INSTALLDIR%\LumaShift.exe" echo true
if not exist "%INSTALLDIR%\LumaShift.exe" echo false

echo UNINSTALLER_EXISTS=
if exist "%INSTALLDIR%\unins000.exe" echo true
if not exist "%INSTALLDIR%\unins000.exe" echo false

echo STARTMENU_SHORTCUT_EXISTS=
if exist "%STARTMENULINK%" echo true
if not exist "%STARTMENULINK%" echo false

echo DESKTOP_SHORTCUT_EXISTS=
if exist "%DESKTOPLINK%" echo true
if not exist "%DESKTOPLINK%" echo false

echo ARP_ENTRY_EXISTS=
reg query "%ARPKEY%" >nul 2>nul && echo true || echo false

echo DISPLAY_NAME=
reg query "%ARPKEY%" /v DisplayName 2>nul | find "DisplayName"

echo DISPLAY_VERSION=
reg query "%ARPKEY%" /v DisplayVersion 2>nul | find "DisplayVersion"

echo PUBLISHER=
reg query "%ARPKEY%" /v Publisher 2>nul | find "Publisher"

echo [launch]
start "" "%STARTMENULINK%"
timeout /t 4 /nobreak >nul
tasklist /fi "IMAGENAME eq LumaShift.exe" | find /i "LumaShift.exe" >nul && echo STARTMENU_LAUNCH=true || echo STARTMENU_LAUNCH=false
taskkill /im LumaShift.exe /f >nul 2>nul

start "" "%DESKTOPLINK%"
timeout /t 4 /nobreak >nul
tasklist /fi "IMAGENAME eq LumaShift.exe" | find /i "LumaShift.exe" >nul && echo DESKTOP_LAUNCH=true || echo DESKTOP_LAUNCH=false
taskkill /im LumaShift.exe /f >nul 2>nul

start "" "%INSTALLDIR%\LumaShift.exe"
timeout /t 4 /nobreak >nul
tasklist /fi "IMAGENAME eq LumaShift.exe" | find /i "LumaShift.exe" >nul && echo INSTALLDIR_LAUNCH=true || echo INSTALLDIR_LAUNCH=false
taskkill /im LumaShift.exe /f >nul 2>nul

echo LOCALAPPDATA_STATE=
if exist "%LOCALAPPDATA%\NvidiaQuickSwapper\state.json" (
  echo true
) else (
  echo false
)

echo [uninstall]
"%INSTALLDIR%\unins000.exe" /VERYSILENT /SUPPRESSMSGBOXES /NORESTART
timeout /t 3 /nobreak >nul

echo INSTALLDIR_REMOVED=
if exist "%INSTALLDIR%" echo false
if not exist "%INSTALLDIR%" echo true

echo ARP_ENTRY_REMOVED=
reg query "%ARPKEY%" >nul 2>nul && echo false || echo true

echo DESKTOP_SHORTCUT_REMOVED=
if exist "%DESKTOPLINK%" echo false
if not exist "%DESKTOPLINK%" echo true

echo STARTMENU_SHORTCUT_REMOVED=
if exist "%STARTMENULINK%" echo false
if not exist "%STARTMENULINK%" echo true

echo LOCALAPPDATA_STATE_STILL_PRESENT=
if exist "%LOCALAPPDATA%\NvidiaQuickSwapper\state.json" (
  echo true
) else (
  echo false
)
