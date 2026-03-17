@echo off
setlocal
start "" "C:\Users\Public\Desktop\LumaShift.lnk"
timeout /t 5 /nobreak >nul
tasklist /fi "IMAGENAME eq LumaShift.exe" | find /i "LumaShift.exe" >nul && echo true || echo false
taskkill /im LumaShift.exe /f >nul 2>nul
