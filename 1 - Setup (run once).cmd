@echo off
rem Turns on the Windows child desktop. Run once; it asks for administrator rights.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Setup-ChildDesktop.ps1"
