@echo off
setlocal
cd /d "%~dp0"

if "%~1"=="" (
  powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Data\tools\Check-Port.ps1"
) else (
  powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Data\tools\Check-Port.ps1" -Path "%~1"
)
exit /b %ERRORLEVEL%
