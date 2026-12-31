$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$errors = @()

Write-Host 'AUTOSAR Configurator V2.3.0 release validation'
Write-Host "Root: $root"

$arxmlFiles = @(Get-ChildItem (Join-Path $root 'Data') -Filter '*.arxml' -Recurse)
foreach ($file in $arxmlFiles) {
    try { [xml]$null = Get-Content -LiteralPath $file.FullName -Raw }
    catch { $errors += "Invalid ARXML: $($file.FullName) - $($_.Exception.Message)" }
}
Write-Host "ARXML files parsed: $($arxmlFiles.Count)"

$exe = Join-Path $root 'Autosar-Configurator.exe'
$runtimeConfig = Join-Path $root 'Autosar-Configurator.runtimeconfig.json'
if (-not (Test-Path -LiteralPath $exe)) { $errors += 'Autosar-Configurator.exe is missing.' }
else {
    try {
        $exeBytes = [System.IO.File]::ReadAllBytes($exe)
        if ($exeBytes.Length -lt 64 -or $exeBytes[0] -ne 0x4D -or $exeBytes[1] -ne 0x5A) {
            $errors += 'Autosar-Configurator.exe is not a valid PE executable.'
        }
        else {
            $peOffset = [BitConverter]::ToInt32($exeBytes, 0x3C)
            $machine = [BitConverter]::ToUInt16($exeBytes, $peOffset + 4)
            if ($machine -ne 0x014C) { $errors += ('Autosar-Configurator.exe is not x86 PE32 (machine 0x{0:X4}).' -f $machine) }
        }
    }
    catch { $errors += "Unable to inspect Autosar-Configurator.exe: $($_.Exception.Message)" }
}
if (-not (Test-Path -LiteralPath $runtimeConfig)) { $errors += 'Autosar-Configurator.runtimeconfig.json is missing.' }
elseif ((Get-Content -LiteralPath $runtimeConfig -Raw) -notmatch 'net8\.0') { $errors += 'The runtime configuration is not .NET 8.' }

$scripts = @(Get-ChildItem (Join-Path $root 'Data\script') -Filter '*.cs' -Recurse)
if ($scripts.Count -ne 37) { $errors += "Expected 37 configurator scripts; found $($scripts.Count)." }
Write-Host "Configurator scripts: $($scripts.Count)"

$generatedUds = Join-Path $root 'Generated\TC375_UDS_MCMCAN'
if (-not (Test-Path -LiteralPath $generatedUds -PathType Container)) {
    $errors += 'Generated TC375 UDS project is missing.'
}
else {
    $unresolved = @(Get-ChildItem $generatedUds -File -Recurse | Select-String -Pattern '@@[A-Z0-9_]+@@')
    if ($unresolved.Count -ne 0) { $errors += "Generated TC375 UDS project has $($unresolved.Count) unresolved template tokens." }
}

$generatedIoHwAb = Join-Path $root 'Generated\IoHwAb_TC375'
if (-not (Test-Path -LiteralPath $generatedIoHwAb -PathType Container)) {
    $errors += 'Generated IoHwAb TC375 regression project is missing.'
}
else {
    $requiredIoHwAbOutput = @(
        'include\IoHwAb_Cfg.h', 'src\IoHwAb.c', 'src\IoHwAb_Cfg.c',
        'adapter\IoHwAb_Mcal_Tc375_iLLD.c.example', 'test\test_iohwab.c',
        'report\IoHwAbGenerationManifest.csv', '.autosar-iohwab-generated'
    )
    foreach ($relative in $requiredIoHwAbOutput) {
        if (-not (Test-Path -LiteralPath (Join-Path $generatedIoHwAb $relative) -PathType Leaf)) {
            $errors += "Generated IoHwAb output is missing: $relative"
        }
    }
    $unresolvedIoHwAb = @(Get-ChildItem $generatedIoHwAb -File -Recurse | Select-String -Pattern '@@[A-Z0-9_]+@@')
    if ($unresolvedIoHwAb.Count -ne 0) { $errors += "Generated IoHwAb project has $($unresolvedIoHwAb.Count) unresolved template tokens." }
    $manifestPath = Join-Path $generatedIoHwAb 'report\IoHwAbGenerationManifest.csv'
    if (Test-Path -LiteralPath $manifestPath -PathType Leaf) {
        $manifestRows = @(Import-Csv -LiteralPath $manifestPath)
        $outputPrefix = [System.IO.Path]::GetFullPath($generatedIoHwAb).TrimEnd([char[]]@('\','/')) + [System.IO.Path]::DirectorySeparatorChar
        foreach ($row in $manifestRows) {
            $relative = [string]$row.RelativePath
            if ([string]::IsNullOrWhiteSpace($relative) -or [System.IO.Path]::IsPathRooted($relative) -or (($relative -split '[\\/]') -contains '..')) {
                $errors += "Unsafe path in IoHwAb generation manifest: $relative"
                continue
            }
            $artifact = [System.IO.Path]::GetFullPath((Join-Path $generatedIoHwAb $relative))
            if (-not $artifact.StartsWith($outputPrefix, [System.StringComparison]::OrdinalIgnoreCase) -or -not (Test-Path -LiteralPath $artifact -PathType Leaf)) {
                $errors += "IoHwAb manifest artifact is missing or outside output: $relative"
                continue
            }
            $actualHash = (Get-FileHash -LiteralPath $artifact -Algorithm SHA256).Hash
            $actualSize = (Get-Item -LiteralPath $artifact).Length
            if (-not $actualHash.Equals([string]$row.SHA256, [System.StringComparison]::OrdinalIgnoreCase) -or $actualSize -ne [int64]$row.SizeBytes) {
                $errors += "IoHwAb manifest mismatch: $relative"
            }
        }
    }
}

$powershell = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
if (-not (Test-Path -LiteralPath $powershell)) { $powershell = 'powershell.exe' }
function Invoke-Check([string]$Script, [string[]]$Arguments) {
    & $powershell -NoProfile -ExecutionPolicy Bypass -File $Script @Arguments
    if ($LASTEXITCODE -ne 0) { $script:errors += "Validation failed: $Script" }
}

Invoke-Check (Join-Path $PSScriptRoot 'Check-ConfiguratorData.ps1') @()
Invoke-Check (Join-Path $PSScriptRoot 'Check-TC375-Target.ps1') @()
Invoke-Check (Join-Path $PSScriptRoot 'Check-Port.ps1') @('-Path', (Join-Path $root 'Data\tests\Port_TC375_Regression.arxml'))
Invoke-Check (Join-Path $PSScriptRoot 'Check-IoHwAb.ps1') @('-Path', (Join-Path $root 'Data\instance\IoHwAb_Template.arxml'))
Invoke-Check (Join-Path $PSScriptRoot 'Check-IoHwAb.ps1') @('-Path', (Join-Path $root 'Data\examples\iohwab_tc375\IoHwAb_TC375_Example.arxml'))

if ($errors.Count -eq 0) {
    Write-Host 'RELEASE VALIDATION PASS' -ForegroundColor Green
    exit 0
}
$errors | ForEach-Object { Write-Host "ERROR: $_" -ForegroundColor Red }
Write-Host "RELEASE VALIDATION FAIL ($($errors.Count) errors)" -ForegroundColor Red
exit 1
