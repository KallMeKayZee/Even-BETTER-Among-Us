@echo off
rem Even BETTER Among Us switch: ebau on / ebau off / ebau status
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0ebau.ps1" %*
rem Started from Win+R or Explorer: keep the window open so the result can be read
echo %cmdcmdline% | find /i "/c" >nul && (echo. & pause)
