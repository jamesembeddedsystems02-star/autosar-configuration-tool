$ErrorActionPreference = "Stop"
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$instance = Join-Path $root "Data\instance"
$template = Join-Path $root "Data\template"

function Read-Key($path) {
    [xml]$x = Get-Content -LiteralPath $path
    $m = $x.SelectSingleNode("//*[local-name()='ECUC-MODULE-CONFIGURATION-VALUES']")
    if ($null -eq $m) { return $null }
    $sn = $m.SelectSingleNode("./*[local-name()='SHORT-NAME']").InnerText
    $dr = $m.SelectSingleNode("./*[local-name()='DEFINITION-REF']").InnerText
    $cv = $m.SelectSingleNode("./*[local-name()='IMPLEMENTATION-CONFIG-VARIANT']").InnerText
    $md = $m.SelectSingleNode("./*[local-name()='MODULE-DESCRIPTION-REF']")
    $mdv = if ($null -ne $md) { $md.InnerText } else { "" }
    return [PSCustomObject]@{ Path=$path; ShortName=$sn; Definition=$dr; UUID=$m.UUID; Variant=$cv; ModuleDescription=$mdv; Key="$sn|$dr|$($m.UUID)|$cv|$mdv"; Semantic="$sn|$dr" }
}

$inst = @(Get-ChildItem $instance -Filter *.arxml | ForEach-Object { Read-Key $_.FullName } | Where-Object { $_ })
$tmpl = @(Get-ChildItem $template -Filter *.arxml | ForEach-Object { Read-Key $_.FullName } | Where-Object { $_ })
$errors = @()

$dups = $inst | Group-Object Semantic | Where-Object Count -gt 1
foreach ($d in $dups) { $errors += "Duplicate instance identity: $($d.Name) => $($d.Group.Path -join ', ')" }

$keys = @{}
foreach ($i in $inst) { $keys[$i.Key] = $true }
foreach ($t in $tmpl) {
    if (-not $keys.ContainsKey($t.Key)) { $errors += "Template has no matching instance identity: $($t.Path) [$($t.Key)]" }
}

$templateKeys = @{}
foreach ($t in $tmpl) { $templateKeys[$t.Key] = $true }
foreach ($i in $inst) {
    if (-not $templateKeys.ContainsKey($i.Key)) { $errors += "Instance has no matching template identity: $($i.Path) [$($i.Key)]" }
}

Write-Host "Instance modules: $($inst.Count)"
Write-Host "Template modules: $($tmpl.Count)"
if ($errors.Count -eq 0) {
    Write-Host "PASS: no duplicate instance identities and instance/template identities match in both directions." -ForegroundColor Green
    exit 0
}
Write-Host "FAIL:" -ForegroundColor Red
$errors | ForEach-Object { Write-Host " - $_" -ForegroundColor Red }
exit 1
