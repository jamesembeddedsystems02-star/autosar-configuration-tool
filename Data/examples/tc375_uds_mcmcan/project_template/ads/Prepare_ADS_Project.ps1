param(
    [Parameter(Mandatory=$true)]
    [string]$BaseProject,
    [string]$OutputProject = "",
    [switch]$KeepOriginalMcmcanSource
)

$ErrorActionPreference = "Stop"

function Fail([string]$msg) {
    Write-Host "ERROR: $msg" -ForegroundColor Red
    exit 1
}

$BaseProject = (Resolve-Path $BaseProject).Path
if (-not (Test-Path (Join-Path $BaseProject ".project"))) { Fail "Base project has no .project file." }
if (-not (Test-Path (Join-Path $BaseProject ".cproject"))) { Fail "Base project has no .cproject file." }
if (-not (Test-Path (Join-Path $BaseProject "Cpu0_Main.c"))) { Fail "Base project has no Cpu0_Main.c." }
if (-not (Test-Path (Join-Path $BaseProject "Libraries"))) { Fail "Base project has no Libraries folder. Import/install the Infineon MCMCAN example libraries first." }

if ([string]::IsNullOrWhiteSpace($OutputProject)) {
    $OutputProject = Join-Path (Split-Path $BaseProject -Parent) "TC375_UDS_MCMCAN_ADS"
}
$OutputProject = [System.IO.Path]::GetFullPath($OutputProject)

if (Test-Path $OutputProject) {
    $stamp = Get-Date -Format "yyyyMMdd_HHmmss"
    $backup = "$OutputProject.backup_$stamp"
    Move-Item $OutputProject $backup
    Write-Host "Existing output moved to $backup"
}

Write-Host "Cloning ADS base project..."
Copy-Item $BaseProject $OutputProject -Recurse

$projectFile = Join-Path $OutputProject ".project"
$cprojectFile = Join-Path $OutputProject ".cproject"

# Rename Eclipse/ADS project while preserving build configuration IDs.
$projectText = Get-Content $projectFile -Raw
$oldNameMatch = [regex]::Match($projectText, '<name>([^<]+)</name>')
if (-not $oldNameMatch.Success) { Fail "Could not determine project name from .project." }
$oldName = $oldNameMatch.Groups[1].Value
$newName = "TC375_UDS_MCMCAN_ADS"
$projectText = $projectText -replace ('<name>' + [regex]::Escape($oldName) + '</name>'), ('<name>' + $newName + '</name>')
Set-Content $projectFile $projectText -Encoding UTF8

$cprojectText = Get-Content $cprojectFile -Raw
$cprojectText = $cprojectText.Replace('/' + $oldName, '/' + $newName)

$includeLine = '<listOptionValue builtIn="false" value="&quot;${workspace_loc:/${ProjName}/UDS/include}&quot;"/>'
if ($cprojectText -notmatch [regex]::Escape('${workspace_loc:/${ProjName}/UDS/include}')) {
    $needle = '<listOptionValue builtIn="false" value="&quot;${workspace_loc:/${ProjName}/}&quot;"/>'
    $cprojectText = $cprojectText.Replace($needle, $needle + "`r`n`t`t`t`t`t`t`t`t`t" + $includeLine)
}

if ($cprojectText -notmatch 'UDS_TARGET_AURIX=1') {
    $cpuLine = '<listOptionValue builtIn="false" value="__CPU__=tc37x"/>'
    $defineLine = '<listOptionValue builtIn="false" value="UDS_TARGET_AURIX=1"/>'
    $cprojectText = $cprojectText.Replace($cpuLine, $cpuLine + "`r`n`t`t`t`t`t`t`t`t`t" + $defineLine)
}
Set-Content $cprojectFile $cprojectText -Encoding UTF8

# The generated project lives one level above this ADS helper folder.
$payloadRoot = Split-Path $PSScriptRoot -Parent
$udsDir = Join-Path $OutputProject "UDS"
New-Item $udsDir -ItemType Directory -Force | Out-Null

foreach ($folder in @("include","src","config","arxml","vectors")) {
    $src = Join-Path $payloadRoot $folder
    if (Test-Path $src) {
        Copy-Item $src (Join-Path $udsDir $folder) -Recurse -Force
    }
}

# Remove host-only/demo integration units from target source tree.
foreach ($name in @("Mcmcan_UdsCan_Host.c","Cpu0_Main_Integration.c")) {
    $p = Join-Path $udsDir ("src\" + $name)
    if (Test-Path $p) { Remove-Item $p -Force }
}

$cpu0Backup = Join-Path $OutputProject "Cpu0_Main_Infineon_Original.c.txt"
Copy-Item (Join-Path $OutputProject "Cpu0_Main.c") $cpu0Backup -Force
Copy-Item (Join-Path $PSScriptRoot "Cpu0_Main_ADS.c") (Join-Path $OutputProject "Cpu0_Main.c") -Force

if (-not $KeepOriginalMcmcanSource) {
    $mcmcan = Join-Path $OutputProject "MCMCAN.c"
    if (Test-Path $mcmcan) {
        Move-Item $mcmcan (Join-Path $OutputProject "MCMCAN_Original_Loopback.c.disabled") -Force
    }
}

$readme = @"
# TC375 UDS MCMCAN - AURIX Development Studio Project

This folder was created by cloning the working Infineon MCMCAN_1_KIT_TC375_LK ADS project and applying the generated UDS stack.

Build configuration:
- Device family: TC37x
- Compiler: use the copied ADS TASKING configuration
- UDS target define: UDS_TARGET_AURIX=1
- Added include path: UDS/include
- CAN: CAN0 Node 0, 500 kbit/s Classical CAN
- Diagnostic IDs: request 0x7E0, functional 0x7DF, response 0x7E8

Import in ADS:
File -> Import -> General -> Existing Projects into Workspace -> Select root directory -> this folder.
Then choose `TriCore Debug (TASKING)` and Build Project.

Hardware note: the project assumes the configured CAN0 RX/TX pin symbols in UDS/include/Uds_Cfg.h. Verify that your board/transceiver is physically connected to those pins and enabled.
"@
Set-Content (Join-Path $OutputProject "README_UDS_ADS.md") $readme -Encoding UTF8

Write-Host ""
Write-Host "ADS UDS project prepared successfully:" -ForegroundColor Green
Write-Host "  $OutputProject"
Write-Host ""
Write-Host "Next: import this folder as an Existing Project in AURIX Development Studio and build TriCore Debug (TASKING)."
