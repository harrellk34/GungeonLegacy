@echo off
cd /d "%~dp0"
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0Install.ps1" %*
echo.
if errorlevel 1 echo Installation did not complete. Copy the error above.
pause
