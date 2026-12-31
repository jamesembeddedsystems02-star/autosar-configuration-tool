$ErrorActionPreference = 'Stop'
$base = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$target = Join-Path $base 'Data\targets\infineon\tc375'
$errors = @()
$required = @(
  'TargetProfile.ini','mcal_modules.csv','peripherals.csv','target_manifest.json',
  'classic-platform\boards\tc375_mcal_adapter\build_config.mk',
  'arxml\combined\TC375_MCAL_Starter.arxml',
  'arxml\starter\IoHwAb_TC375_Starter.arxml'
)
foreach ($r in $required) { if (-not (Test-Path (Join-Path $target $r))) { $errors += "Missing: $r" } }
$ioHwAbRequired = @(
  'Data\bswmd\AutosarConfigurator_EcucDefs_IoHwAb.arxml',
  'Data\instance\IoHwAb_Template.arxml',
  'Data\template\IoHwAb_Template.arxml',
  'Data\generate\IoHwAbGenerator.ini',
  'Data\generate\iohwab\runtime\src\IoHwAb.c',
  'Data\script\Generate\IOHardwareAbstraction\GenerateIoHwAbCode.cs',
  'Data\tools\Check-IoHwAb.ps1'
)
foreach ($r in $ioHwAbRequired) { if (-not (Test-Path (Join-Path $base $r))) { $errors += "Missing IoHwAb integration file: $r" } }
$moduleMap = Join-Path $target 'mcal_modules.csv'
if ((Test-Path -LiteralPath $moduleMap) -and -not (Select-String -LiteralPath $moduleMap -Pattern '^IoHwAb,' -Quiet)) {
  $errors += 'mcal_modules.csv does not contain the IoHwAb target mapping.'
}
$starters = Get-ChildItem (Join-Path $target 'arxml\starter') -Filter '*.arxml' -ErrorAction SilentlyContinue
foreach ($f in $starters) { try { [xml]$x = Get-Content $f.FullName -Raw } catch { $errors += "Invalid XML: $($f.Name) - $($_.Exception.Message)" } }
$inst = Get-ChildItem (Join-Path $base 'Data\instance') -Filter '*.arxml'
$seen = @{}
foreach ($f in $inst) {
  try {
    [xml]$x = Get-Content $f.FullName -Raw
    $nsm = New-Object System.Xml.XmlNamespaceManager($x.NameTable)
    $nsm.AddNamespace('a','http://autosar.org/schema/r4.0')
    foreach ($m in $x.SelectNodes('//a:ECUC-MODULE-CONFIGURATION-VALUES',$nsm)) {
      $id = "$($m.'SHORT-NAME')|$($m.'DEFINITION-REF'.InnerText)"
      if ($seen.ContainsKey($id)) { $errors += "Duplicate active ECUC identity: $id" } else { $seen[$id] = $f.Name }
    }
  } catch { $errors += "Invalid active ARXML: $($f.Name)" }
}
Write-Host "TC375 starter ARXML files: $($starters.Count)"
Write-Host "Active ECUC identities: $($seen.Count)"
if ($errors.Count -eq 0) { Write-Host 'TC375 VALIDATION PASS'; exit 0 }
$errors | ForEach-Object { Write-Host "ERROR: $_" }
Write-Host "TC375 VALIDATION FAIL ($($errors.Count) errors)"; exit 1
