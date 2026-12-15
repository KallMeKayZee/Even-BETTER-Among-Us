@echo off
rem Double-click this to install Even BETTER Among Us.
rem Windows blocks .ps1 scripts by default, so this starts Install-EvenBetter.ps1 with scripts allowed for this one run.
title Even BETTER Among Us installer
cd /d "%~dp0"
if not exist "%~dp0Install-EvenBetter.ps1" (
    echo Install-EvenBetter.ps1 is missing. Extract the whole zip first, then run this again.
    pause
    exit /b 1
)
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Install-EvenBetter.ps1" %*
