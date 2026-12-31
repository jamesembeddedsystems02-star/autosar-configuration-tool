@echo off
setlocal
cd /d "%~dp0"
set "iohwab_file=%~1"
if not defined iohwab_file set "iohwab_file=%~dp0Data\instance\IoHwAb_Template.arxml"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Data\tools\Check-IoHwAb.ps1" -Path "%iohwab_file%"
exit /b %ERRORLEVEL%
