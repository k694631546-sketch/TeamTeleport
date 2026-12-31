@echo off
setlocal
echo TeamTeleport 2.0.0 - close Sons Of The Forest before installation.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0build-teamteleport.ps1" -Test -Install
if errorlevel 1 (
  echo Installation did not complete. Check the message above.
  pause
  exit /b 1
)
echo Done. Start the game and press F9 in multiplayer.
pause
