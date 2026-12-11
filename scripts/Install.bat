@echo off
title Install Godot Preview Handler
echo Requesting Administrator privileges to register Godot Preview Handler...
powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process powershell -ArgumentList '-NoProfile -ExecutionPolicy Bypass -File \"%~dp0Install.ps1\" -BinDir \"%~dp0\"' -Verb RunAs -Wait"
echo.
pause
