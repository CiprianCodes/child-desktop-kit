@echo off
rem Opens your child desktop in a window. For another size add for example: -Width 1600 -Height 900
start "" powershell.exe -STA -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "%~dp0Open-ChildDesktop.ps1"
