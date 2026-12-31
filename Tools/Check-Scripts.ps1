# Compiles every configurator script against a built app. The app compiles scripts only
# when they are used, so errors would otherwise stay hidden until a user clicks the menu.
param([Parameter(Mandatory)][string]$AppDir, [string]$Root = (Split-Path -Parent $PSScriptRoot))
$ErrorActionPreference = 'Stop'

$sdk = & dotnet --list-sdks | Select-Object -Last 1
if ($sdk -notmatch '^(\S+) \[(.+)\]$') { throw 'No .NET SDK was found.' }
$csc = Join-Path $Matches[2] (Join-Path $Matches[1] 'Roslyn\bincore\csc.dll')

$references = foreach ($dll in Get-ChildItem $AppDir -Filter *.dll) {
    try { [void][Reflection.AssemblyName]::GetAssemblyName($dll.FullName); "-r:`"$($dll.FullName)`"" } catch { }
}
$responseFile = Join-Path ([IO.Path]::GetTempPath()) 'script-references.rsp'
$output = Join-Path ([IO.Path]::GetTempPath()) 'script-check.dll'
$references | Set-Content $responseFile

$failed = 0
$scripts = @(Get-ChildItem (Join-Path $Root 'Data\script') -Filter *.cs -Recurse)
foreach ($script in $scripts) {
    $log = & dotnet $csc -nologo -noconfig -nostdlib -warn:0 -langversion:9 -platform:x86 -target:library "-out:$output" "@$responseFile" $script.FullName
    if ($LASTEXITCODE -ne 0) { $failed++; Write-Host "FAIL $($script.FullName)"; $log | Write-Host }
}
Write-Host "Scripts compiled: $($scripts.Count - $failed) of $($scripts.Count)"
if ($failed -gt 0) { exit 1 }
exit 0
