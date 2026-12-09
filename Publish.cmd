@echo off
chcp 65001 >nul
title Publish NoteTasker
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Publish.ps1" %*
echo.
pause
