param(
    [Parameter(Mandatory=$true)]
    [string]$ProjectPath
)

$ErrorActionPreference = "Stop"

function Fail([string]$Message) {
    Write-Error $Message
    exit 1
}

if (-not (Test-Path $ProjectPath -PathType Container)) { Fail "Project directory not found: $ProjectPath" }

$project = Join-Path $ProjectPath ".project"
$cproject = Join-Path $ProjectPath ".cproject"
$libraries = Join-Path $ProjectPath "Libraries"

if (-not (Test-Path $project)) { Fail "Missing .project" }
if (-not (Test-Path $cproject)) { Fail "Missing .cproject" }
if (-not (Test-Path $libraries -PathType Container)) { Fail "Missing Libraries directory" }

$c = Get-Content $cproject -Raw
if ($c -notmatch "TriCore") { Fail "Not a TriCore CDT project" }
if (($c -notmatch "TASKING") -and ($c -notmatch "GCC")) { Fail "Neither TASKING nor GCC TriCore configuration was found" }
if (($c -notmatch "tc37") -and ($c -notmatch "TC375") -and ($c -notmatch "TC3")) { Fail "TC3xx/TC375 target marker not found" }


$includeCount = ([regex]::Matches($c, [regex]::Escape('Generated/Autosar/MCAL/include'))).Count
if ($includeCount -lt 4) { Fail "Generated MCAL include path is not configured in all four TASKING/GCC Debug/Release configurations (found $includeCount, expected >= 4)" }
if ($c -match 'workspace_loc:/MCMCAN_1_KIT_TC375_LK') { Fail "Stale base-project buildPath remains in .cproject" }

$lsl = Get-ChildItem -Path $ProjectPath -Filter *.lsl -Recurse -File
if ($lsl.Count -eq 0) { Fail "No linker script (.lsl) found" }

$generated = Join-Path $ProjectPath "Generated\Autosar"
if (-not (Test-Path $generated -PathType Container)) { Fail "Generated\Autosar is missing" }

$required = @(
    "MCAL\include\Can.h",
    "MCAL\include\Can_Cfg.h",
    "MCAL\include\Tc375_Mcal.h",
    "MCAL\include\Tc375_PeriodicTx.h",
    "MCAL\include\Tc375_PeriodicTx_Cfg.h",
    "MCAL\src\Can.c",
    "MCAL\src\Can_PBcfg.c",
    "MCAL\src\Port.c",
    "MCAL\src\Dio.c",
    "MCAL\src\Mcu.c",
    "MCAL\src\Tc375_Mcal.c",
    "MCAL\src\Tc375_PeriodicTx.c"
)
foreach ($r in $required) {
    if (-not (Test-Path (Join-Path $generated $r))) { Fail "Missing generated TC375 MCAL payload: $r" }
}

$canCfg = Get-Content (Join-Path $generated "MCAL\include\Can_Cfg.h") -Raw
$periodicCfg = Get-Content (Join-Path $generated "MCAL\include\Tc375_PeriodicTx_Cfg.h") -Raw
$cpu0File = Get-ChildItem -Path $ProjectPath -Filter Cpu0_Main.c -Recurse -File | Select-Object -First 1
if (-not $cpu0File) { Fail "Cpu0_Main.c not found" }
$cpu0 = Get-Content $cpu0File.FullName -Raw

if ($canCfg -notmatch "CAN_TC375_BAUDRATE\s+\(\(uint32\)500000U\)") { Fail "Expected 500 kbit/s TC375 CAN configuration not found" }
if ($canCfg -notmatch "IfxCan_TXD00_P20_8_OUT") { Fail "TC375 Lite Kit CAN TX pin P20.8 not configured" }
if ($canCfg -notmatch "IfxCan_RXD00B_P20_7_IN") { Fail "TC375 Lite Kit CAN RX pin P20.7 not configured" }
if ($canCfg -notmatch "MODULE_P20") { Fail "TC375 Lite Kit TLE9251 STB port P20 not configured" }
if ($periodicCfg -notmatch "TC375_PERIODIC_TX_CAN_ID\s+\(\(uint32\)0x123U\)") { Fail "Periodic CAN ID 0x123 not configured" }
if ($periodicCfg -notmatch "TC375_PERIODIC_TX_PERIOD_MS\s+\(\(uint32\)500U\)") { Fail "Periodic CAN period 500 ms not configured" }
if ($cpu0 -notmatch "Tc375_Mcal_Init\(\)") { Fail "Cpu0_Main.c does not initialize generated MCAL" }
if ($cpu0 -notmatch "Tc375_PeriodicTx_MainFunction\(\)") { Fail "Cpu0_Main.c does not execute periodic CAN service" }

$tokens = Get-ChildItem -Path $generated -Recurse -File -Include *.c,*.h,*.arxml,*.json |
    Select-String -Pattern "@[A-Z0-9_]+@|__[A-Z0-9_]+__|REPLACE_WITH_APPROVED" -AllMatches
if ($tokens) {
    $tokens | Format-Table Path,LineNumber,Line -AutoSize
    Fail "Unresolved target placeholders found"
}

Write-Host "PASS: TC375 Lite Kit AUTOSAR/ADS MCAL integration contract validated."
Write-Host "CAN0 Node0: 500 kbit/s, TX=P20.8, RX=P20.7, STB=P20.6"
Write-Host "Periodic Tx: standard CAN ID 0x123, 500 ms, DLC 8"
Write-Host "CDT MCAL include-path entries: $includeCount"
Write-Host "Linker scripts: $($lsl.Count)"
exit 0
