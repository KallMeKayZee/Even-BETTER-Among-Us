@echo off
rem Auto Farm watchdog: restarts Among Us if it closes, crashes or hangs while the farm runs. Close this window to end it.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0ebau.ps1" watch
pause
