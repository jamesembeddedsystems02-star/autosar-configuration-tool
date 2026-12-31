@echo off
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Tools\Validate-Adaptive-AUTOSAR.ps1" -Root "%~dp0."
if errorlevel 1 (
  echo.
  echo Adaptive AUTOSAR validation failed.
  pause
  exit /b 1
)
echo.
echo Adaptive AUTOSAR validation passed.
pause
