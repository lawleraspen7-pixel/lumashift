@echo off
setlocal

set "INSTALLDIR=C:\Temp\LumaShiftTest"
if not exist "%INSTALLDIR%\unins000.exe" exit /b 1
start /wait "" "%INSTALLDIR%\unins000.exe" /VERYSILENT /SUPPRESSMSGBOXES /NORESTART
exit /b %ERRORLEVEL%
