@echo off
setlocal
if "%~1"=="" (
  echo Usage: Prepare_ADS_Project.cmd ^<path-to-working-MCMCAN_1_KIT_TC375_LK-project^> [output-folder]
  exit /b 1
)
set OUTARG=
if not "%~2"=="" set OUTARG=-OutputProject "%~2"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Prepare_ADS_Project.ps1" -BaseProject "%~1" %OUTARG%
endlocal
