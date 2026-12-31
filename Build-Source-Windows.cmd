@echo off
setlocal
cd /d "%~dp0"

where dotnet.exe >nul 2>nul
if errorlevel 1 (
  echo ERROR: .NET 8 SDK is required to rebuild the source.
  echo The packaged application itself does not require an SDK or runtime installation.
  exit /b 2
)

set "publish_dir=%~dp0Build\Autosar-Configurator.V2.0.1-win-x86"

dotnet.exe publish "%~dp0Source\Autosar-Configurator\Autosar-Configurator.csproj" ^
  -c Release -r win-x86 --self-contained true ^
  -p:EnableWindowsTargeting=true ^
  -o "%publish_dir%"
if errorlevel 1 exit /b %ERRORLEVEL%

robocopy "%~dp0Data" "%publish_dir%\Data" /E /NFL /NDL /NJH /NJS /NP >nul
if errorlevel 8 exit /b 8
robocopy "%~dp0Generated" "%publish_dir%\Generated" /E /NFL /NDL /NJH /NJS /NP >nul
if errorlevel 8 exit /b 8
robocopy "%~dp0Projects" "%publish_dir%\Projects" /E /NFL /NDL /NJH /NJS /NP >nul
if errorlevel 8 exit /b 8
robocopy "%~dp0Documentation" "%publish_dir%\Documentation" /E /NFL /NDL /NJH /NJS /NP >nul
if errorlevel 8 exit /b 8

for %%F in (Run-AUTOSAR-Configurator.cmd Run-AUTOSAR-Configurator-FIXED.cmd Validate-Release.cmd Validate-Port.cmd Validate-IoHwAb.cmd NOTICE_CLASSIC_PLATFORM.txt AUTOSAR_CONFIGURATOR_V1.9.1_README.md CHANGELOG_V2.0.1.md TEST_REPORT_V1.9.1.md AUTOSAR_CONFIGURATOR_V1.9.1_VALIDATION.json) do (
  if exist "%~dp0%%F" copy /y "%~dp0%%F" "%publish_dir%\%%F" >nul
)

echo Complete V2.0.1 build published to "%publish_dir%".
exit /b 0
