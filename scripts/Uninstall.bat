@echo off
title Uninstall Godot Preview Handler
echo Requesting Administrator privileges to unregister Godot Preview Handler...
powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process powershell -ArgumentList '-NoProfile -ExecutionPolicy Bypass -File \"%~dp0Uninstall.ps1\" -BinDir \"%~dp0\"' -Verb RunAs -Wait"
echo.
pause
