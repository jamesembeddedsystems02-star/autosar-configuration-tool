param([string]$Root = (Split-Path -Parent $PSScriptRoot))
$ErrorActionPreference = 'Stop'
$model = Join-Path $Root 'Data\adaptive\AdaptiveProject.xml'
$catalog = Join-Path $Root 'Data\adaptive\AdaptiveModuleCatalog.xml'
if (-not (Test-Path $model)) { throw "Adaptive model not found: $model" }
[xml]$xml = Get-Content -Raw $model
[xml]$catalogXml = Get-Content -Raw $catalog
if ($xml.DocumentElement.get_Name() -ne 'AdaptiveProject') { throw 'Invalid AdaptiveProject root.' }
$required = @('Name','AutosarRelease','Namespace','Target','Machine')
foreach ($name in $required) {
    if ([string]::IsNullOrWhiteSpace($xml.AdaptiveProject.GetAttribute($name))) { throw "Missing project attribute: $name" }
}
if ($xml.SelectNodes('/AdaptiveProject/ServiceInterface').Count -lt 1) { throw 'At least one ServiceInterface is required.' }
if ($xml.SelectNodes('/AdaptiveProject/ServiceInstance').Count -lt 1) { throw 'At least one ServiceInstance is required.' }
if ($xml.SelectNodes('/AdaptiveProject/Executable').Count -lt 1) { throw 'At least one Executable is required.' }
$scripts = @(
 'Data\script\Adaptive\Project\AdaptiveProjectEditor.cs',
 'Data\script\Adaptive\Model\AddServiceElement.cs',
 'Data\script\Adaptive\Validate\ValidateAdaptiveProject.cs',
 'Data\script\Adaptive\Studio\OpenAdaptiveAutosarStudio.cs',
 'Data\script\Generate\Adaptive\GenerateAdaptiveArtifacts.cs'
)
foreach ($relative in $scripts) { if (-not (Test-Path (Join-Path $Root $relative))) { throw "Missing script: $relative" } }
Write-Host 'Adaptive AUTOSAR extension structure: PASS' -ForegroundColor Green
Write-Host "Project: $($xml.AdaptiveProject.Name)"
Write-Host "Target:  $($xml.AdaptiveProject.Target)"
Write-Host "Services: $($xml.SelectNodes('/AdaptiveProject/ServiceInterface').Count)"
Write-Host "Adaptive modules: $($catalogXml.SelectNodes('/AdaptiveModuleCatalog/Module').Count)"
Write-Host "Configuration parameters: $($catalogXml.SelectNodes('//Parameter').Count)"
if (-not (Test-Path (Join-Path $Root 'Source\Autosar-Configurator\AdaptiveUi\AdaptiveMainForm.cs'))) { throw 'Compiled Adaptive window source is missing.' }
