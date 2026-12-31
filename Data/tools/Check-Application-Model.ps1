$ErrorActionPreference = 'Stop'
$base = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$model = Join-Path $base 'Data\application\ActiveApplication.xml'
if (-not (Test-Path $model)) { throw "Application model not found: $model" }
[xml]$xml = Get-Content -LiteralPath $model -Raw
if ($xml.ApplicationProject -eq $null) { throw 'Root ApplicationProject element is missing.' }
$issues = New-Object System.Collections.Generic.List[string]
$swcs = @{}; foreach($x in $xml.ApplicationProject.Components.Swc){ if($swcs.ContainsKey($x.Name)){$issues.Add("Duplicate SWC: $($x.Name)")}else{$swcs[$x.Name]=$true} }
$ifs = @{}; foreach($x in $xml.ApplicationProject.Interfaces.Interface){ if($ifs.ContainsKey($x.Name)){$issues.Add("Duplicate interface: $($x.Name)")}else{$ifs[$x.Name]=$true} }
foreach($p in $xml.ApplicationProject.Ports.Port){ if(-not $swcs.ContainsKey($p.Swc)){$issues.Add("Port $($p.Name) references unknown SWC $($p.Swc)")}; if(-not $ifs.ContainsKey($p.Interface)){$issues.Add("Port $($p.Name) references unknown interface $($p.Interface)")} }
foreach($m in $xml.ApplicationProject.Mappings.Mapping){ $core=0; if(-not [int]::TryParse([string]$m.Core,[ref]$core) -or $core -lt 0 -or $core -gt 2){$issues.Add("Invalid TC375 core on $($m.InstanceName): $($m.Core)")} }
Write-Host "Project: $($xml.ApplicationProject.Name)"
Write-Host "SWCs: $(@($xml.ApplicationProject.Components.Swc).Count)"
Write-Host "Interfaces: $(@($xml.ApplicationProject.Interfaces.Interface).Count)"
Write-Host "Ports: $(@($xml.ApplicationProject.Ports.Port).Count)"
Write-Host "Runnables: $(@($xml.ApplicationProject.Runnables.Runnable).Count)"
Write-Host "Mappings: $(@($xml.ApplicationProject.Mappings.Mapping).Count)"
if($issues.Count -gt 0){ Write-Host "VALIDATION FAIL ($($issues.Count) issues)" -ForegroundColor Red; $issues | ForEach-Object { Write-Host " - $_" }; exit 1 }
Write-Host 'VALIDATION PASS' -ForegroundColor Green
