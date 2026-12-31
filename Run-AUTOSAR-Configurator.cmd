@echo off
setlocal
cd /d "%~dp0"

if not exist "Logs" mkdir "Logs"
if not exist "Autosar-Configurator.exe" (
  echo ERROR: Autosar-Configurator.exe is missing.
  exit /b 2
)

"%~dp0Autosar-Configurator.exe"
set "app_exit=%ERRORLEVEL%"
if not "%app_exit%"=="0" (
  echo.
  echo AUTOSAR Configurator exited with code %app_exit%.
  echo Review Logs\AutosarConfigurator-crash.log if it was created.
)
exit /b %app_exit%
