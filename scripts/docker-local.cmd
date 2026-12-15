@echo off
rem Double-click or run from a terminal: builds TripTix on this computer and starts it in Docker with local images only.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0docker-local.ps1"
if errorlevel 1 pause
