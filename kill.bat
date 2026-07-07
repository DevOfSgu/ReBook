@echo off
title Kill ReBook Processes

echo Killing dotnet processes...
taskkill /f /im dotnet.exe 2>nul
taskkill /f /im ReBook.Api.exe 2>nul

echo Killing ngrok process...
taskkill /f /im ngrok.exe 2>nul

echo All specified processes have been stopped!
pause
