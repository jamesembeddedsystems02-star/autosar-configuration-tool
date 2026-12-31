@echo off
setlocal EnableExtensions
cd /d "%~dp0"

echo ============================================================
echo AUTOSAR Configurator - TC375 Fixed Launcher
echo Boolean ECUC value repair + configurator startup
echo ============================================================

if not exist "%~dp0Autosar-Configurator.exe" (
  echo ERROR: Autosar-Configurator.exe is missing.
  exit /b 2
)

if not exist "%~dp0Logs" mkdir "%~dp0Logs"

rem Repair malformed legacy/imported boolean ECUC entries before the GUI loads.
rem This specifically prevents values such as 0/1 from being pushed into
rem IDENTIFIER-restricted textual XML fields.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Data\tools\Repair-AUTOSAR-BooleanValues.ps1" > "%~dp0Logs\BooleanRepair.log" 2>&1
if errorlevel 1 (
  echo WARNING: Boolean repair returned an error. See Logs\BooleanRepair.log
  echo The configurator will still be started.
)

"%~dp0Autosar-Configurator.exe"
set "app_exit=%ERRORLEVEL%"
if not "%app_exit%"=="0" (
  echo.
  echo AUTOSAR Configurator exited with code %app_exit%.
  echo Review Logs\BooleanRepair.log and Logs\AutosarConfigurator-crash.log if present.
)
exit /b %app_exit%
