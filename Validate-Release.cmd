@echo off
setlocal
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Data\tools\Test-Release.ps1"
set "test_exit=%ERRORLEVEL%"
echo.
if "%test_exit%"=="0" (
  echo Release validation passed.
) else (
  echo Release validation failed with exit code %test_exit%.
)
exit /b %test_exit%
