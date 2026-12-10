@echo off
rem Checks whether moving the mouse fast makes Windows stall (the stutter when circling the menu buttons).
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0ebau.ps1" mousetest
pause
