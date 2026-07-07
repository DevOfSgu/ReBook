@echo off
title Start ReBook App and Ngrok

echo Starting ReBook API...
start "ReBook API" cmd /k "cd /d "%~dp0src\ReBook.Api" && dotnet run"

echo Starting Ngrok...
start "Ngrok Tunnel" cmd /k "cd /d "D:\tools\ngrok" && ngrok.exe http http://localhost:5043"

echo Startup commands executed!
pause
