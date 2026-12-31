$ErrorActionPreference = 'Stop'
$base = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$project = Join-Path $base 'Projects\classic-platform-master'
$data = Join-Path $base 'Data\projects\classic-platform'
$scripts = @(
  'Data\script\Project\ClassicPlatform\Analyze\AnalyzeClassicPlatform.cs',
  'Data\script\Project\ClassicPlatform\Configure\ConfigureClassicPlatform.cs',
  'Data\script\Project\ClassicPlatform\Sync\ImportClassicConfig.cs',
  'Data\script\Generate\ClassicPlatform\Overlay\GenerateClassicPlatformOverlay.cs'
)

if (!(Test-Path $project)) { throw "Missing integrated project: $project" }
if (!(Test-Path (Join-Path $project 'LICENSE.md'))) { throw 'Classic Platform LICENSE.md is missing.' }
if (!(Test-Path (Join-Path $project 'boards\build_config_bsw.mk'))) { throw 'Classic Platform board build metadata is missing.' }
foreach ($s in $scripts) {
  $p = Join-Path $base $s
  if (!(Test-Path $p)) { throw "Missing integration script: $s" }
}
$boards = Get-ChildItem (Join-Path $project 'boards') -Directory | Where-Object { Test-Path (Join-Path $_.FullName 'build_config.mk') }
$mods = Get-ChildItem $project -Recurse -Filter '*.mod.mk'
Write-Host "Classic Platform integration PASS"
Write-Host "Board profiles: $($boards.Count)"
Write-Host "Module make fragments: $($mods.Count)"
Write-Host "Module map: $(Join-Path $data 'module_map.csv')"
