param(
    [string]$Path = ""
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
if ([string]::IsNullOrWhiteSpace($Path)) {
    $Path = Join-Path $root 'Data\instance\IoHwAb_Template.arxml'
}
$Path = [System.IO.Path]::GetFullPath($Path)
$script:errors = [System.Collections.Generic.List[string]]::new()
$script:warnings = [System.Collections.Generic.List[string]]::new()
$script:ids = @{}
$script:macros = @{}
$counts = @{ Digital = 0; Analog = 0; Pwm = 0; Capture = 0 }

function Add-Error([string]$Message) { $script:errors.Add($Message) }
function Add-Warning([string]$Message) { $script:warnings.Add($Message) }

function Get-ChildText($Node, [string]$Name) {
    $child = $Node.SelectSingleNode("./*[local-name()='$Name']")
    if ($null -eq $child) { return '' }
    return $child.InnerText.Trim()
}

function Get-LastSegment([string]$Value) {
    if ([string]::IsNullOrWhiteSpace($Value)) { return '' }
    return ($Value.Trim().TrimEnd('/') -split '/')[-1]
}

function Read-Values($Container) {
    $values = @{}
    foreach ($valueNode in @($Container.SelectNodes("./*[local-name()='PARAMETER-VALUES']/*[substring(local-name(), string-length(local-name()) - string-length('PARAM-VALUE') + 1) = 'PARAM-VALUE']"))) {
        $name = Get-LastSegment (Get-ChildText $valueNode 'DEFINITION-REF')
        $value = Get-ChildText $valueNode 'VALUE'
        if ([string]::IsNullOrWhiteSpace($name)) { Add-Error "Parameter without DEFINITION-REF in $(Get-ChildText $Container 'SHORT-NAME')."; continue }
        if ($values.ContainsKey($name)) { Add-Error "Duplicate parameter $name in $(Get-ChildText $Container 'SHORT-NAME')."; continue }
        $values[$name] = $value
    }
    return $values
}

function Require-Value($Values, [string]$Name, [string]$ContainerName) {
    if (-not $Values.ContainsKey($Name) -or [string]::IsNullOrWhiteSpace([string]$Values[$Name])) {
        Add-Error "${ContainerName}: required parameter $Name is missing or empty."
        return $null
    }
    return ([string]$Values[$Name]).Trim()
}

function Read-Boolean($Values, [string]$Name, [string]$ContainerName) {
    $text = Require-Value $Values $Name $ContainerName
    if ($null -eq $text) { return $null }
    if ($text -match '^(?i:true|1)$') { return $true }
    if ($text -match '^(?i:false|0)$') { return $false }
    Add-Error "${ContainerName}: $Name must be true, false, 1 or 0."
    return $null
}

function Read-UInt($Values, [string]$Name, [string]$ContainerName, [uint64]$Minimum, [uint64]$Maximum) {
    $text = Require-Value $Values $Name $ContainerName
    if ($null -eq $text) { return $null }
    try {
        $number = if ($text.StartsWith('0x', [System.StringComparison]::OrdinalIgnoreCase)) {
            [Convert]::ToUInt64($text.Substring(2), 16)
        } else {
            [Convert]::ToUInt64($text, [Globalization.CultureInfo]::InvariantCulture)
        }
        if ($number -lt $Minimum -or $number -gt $Maximum) { throw 'out of range' }
        return $number
    } catch {
        Add-Error "${ContainerName}: $Name must be in range $Minimum..$Maximum."
        return $null
    }
}

function Read-Double($Values, [string]$Name, [string]$ContainerName) {
    $text = Require-Value $Values $Name $ContainerName
    if ($null -eq $text) { return $null }
    $number = 0.0
    if (-not [double]::TryParse($text, [Globalization.NumberStyles]::Float, [Globalization.CultureInfo]::InvariantCulture, [ref]$number) -or [double]::IsNaN($number) -or [double]::IsInfinity($number)) {
        Add-Error "${ContainerName}: $Name must be a finite floating-point value using '.' as the decimal separator."
        return $null
    }
    return $number
}

function Read-Enum($Values, [string]$Name, [string]$ContainerName, [string[]]$Allowed) {
    $text = Require-Value $Values $Name $ContainerName
    if ($null -eq $text) { return $null }
    $value = $text.ToUpperInvariant()
    if ($Allowed -notcontains $value) {
        Add-Error "${ContainerName}: $Name must be one of $($Allowed -join ', ')."
        return $null
    }
    return $value
}

function Register-Signal($Container, $Values) {
    $name = Get-ChildText $Container 'SHORT-NAME'
    if ([string]::IsNullOrWhiteSpace($name)) { Add-Error 'Signal container SHORT-NAME is missing.'; return }
    $id = Read-UInt $Values 'IoHwAbSignalId' $name 0 65535
    if ($null -ne $id) {
        $idKey = [string]$id
        if ($script:ids.ContainsKey($idKey)) { Add-Error "Duplicate IoHwAbSignalId $id in $($script:ids[$idKey]) and $name." }
        else { $script:ids[$idKey] = $name }
    }
    $macro = ($name -replace '[^A-Za-z0-9_]', '_').ToUpperInvariant()
    if ($macro -match '^[0-9]') { $macro = "_$macro" }
    if ($script:macros.ContainsKey($macro)) { Add-Error "Signal names $($script:macros[$macro]) and $name produce the same C macro $macro." }
    else { $script:macros[$macro] = $name }
}

if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
    Write-Host "ERROR: IoHwAb ARXML does not exist: $Path" -ForegroundColor Red
    exit 2
}

try { [xml]$document = Get-Content -LiteralPath $Path -Raw }
catch { Write-Host "ERROR: Invalid XML: $($_.Exception.Message)" -ForegroundColor Red; exit 2 }

$modules = @($document.SelectNodes("//*[local-name()='ECUC-MODULE-CONFIGURATION-VALUES']") | Where-Object {
    (Get-ChildText $_ 'SHORT-NAME') -ieq 'IoHwAb' -or (Get-LastSegment (Get-ChildText $_ 'DEFINITION-REF')) -ieq 'IoHwAb'
})
if ($modules.Count -ne 1) {
    Add-Error "Expected exactly one IoHwAb ECUC module; found $($modules.Count)."
} else {
    $generalCount = 0
    foreach ($container in @($modules[0].SelectNodes("./*[local-name()='CONTAINERS']/*[local-name()='ECUC-CONTAINER-VALUE']"))) {
        $name = Get-ChildText $container 'SHORT-NAME'
        $type = Get-LastSegment (Get-ChildText $container 'DEFINITION-REF')
        $values = Read-Values $container
        switch ($type) {
            'IoHwAbGeneral' {
                $generalCount++
                [void](Read-Boolean $values 'IoHwAbDevErrorDetect' $name)
                [void](Read-Boolean $values 'IoHwAbVersionInfoApi' $name)
                [void](Read-Boolean $values 'IoHwAbSafetyChecks' $name)
                [void](Read-UInt $values 'IoHwAbMainFunctionPeriodMs' $name 1 1000)
                [void](Read-Enum $values 'IoHwAbInvalidSignalHandling' $name @('IOHWAB_RETURN_ERROR','IOHWAB_USE_DEFAULT'))
            }
            'IoHwAbDigitalSignal' {
                $counts.Digital++
                Register-Signal $container $values
                [void](Read-UInt $values 'IoHwAbMcalChannelId' $name 0 65535)
                [void](Read-Enum $values 'IoHwAbDigitalDirection' $name @('IOHWAB_DIGITAL_INPUT','IOHWAB_DIGITAL_OUTPUT'))
                [void](Read-Enum $values 'IoHwAbActivePolarity' $name @('IOHWAB_ACTIVE_HIGH','IOHWAB_ACTIVE_LOW'))
                [void](Read-Enum $values 'IoHwAbDefaultLevel' $name @('IOHWAB_LOW','IOHWAB_HIGH'))
                [void](Read-Enum $values 'IoHwAbSafeLevel' $name @('IOHWAB_LOW','IOHWAB_HIGH'))
                [void](Read-Boolean $values 'IoHwAbReadbackEnabled' $name)
            }
            'IoHwAbAnalogSignal' {
                $counts.Analog++
                Register-Signal $container $values
                [void](Read-UInt $values 'IoHwAbAdcGroupId' $name 0 65535)
                [void](Read-UInt $values 'IoHwAbAdcChannelId' $name 0 65535)
                $rawMinimum = Read-UInt $values 'IoHwAbRawMinimum' $name 0 ([uint32]::MaxValue)
                $rawMaximum = Read-UInt $values 'IoHwAbRawMaximum' $name 1 ([uint32]::MaxValue)
                $physicalMinimum = Read-Double $values 'IoHwAbPhysicalMinimum' $name
                $physicalMaximum = Read-Double $values 'IoHwAbPhysicalMaximum' $name
                [void](Read-UInt $values 'IoHwAbFilterSamples' $name 1 64)
                if ($null -ne $rawMinimum -and $null -ne $rawMaximum -and $rawMinimum -ge $rawMaximum) { Add-Error "${name}: IoHwAbRawMinimum must be less than IoHwAbRawMaximum." }
                if ($null -ne $physicalMinimum -and $null -ne $physicalMaximum -and $physicalMinimum -ge $physicalMaximum) { Add-Error "${name}: IoHwAbPhysicalMinimum must be less than IoHwAbPhysicalMaximum." }
            }
            'IoHwAbPwmSignal' {
                $counts.Pwm++
                Register-Signal $container $values
                [void](Read-UInt $values 'IoHwAbMcalChannelId' $name 0 65535)
                $default = Read-UInt $values 'IoHwAbDefaultDutyPermille' $name 0 1000
                $safe = Read-UInt $values 'IoHwAbSafeDutyPermille' $name 0 1000
                $minimum = Read-UInt $values 'IoHwAbMinimumDutyPermille' $name 0 1000
                $maximum = Read-UInt $values 'IoHwAbMaximumDutyPermille' $name 0 1000
                [void](Read-UInt $values 'IoHwAbPeriodTicks' $name 1 ([uint32]::MaxValue))
                [void](Read-Enum $values 'IoHwAbActivePolarity' $name @('IOHWAB_ACTIVE_HIGH','IOHWAB_ACTIVE_LOW'))
                if ($null -ne $minimum -and $null -ne $maximum -and $minimum -gt $maximum) { Add-Error "${name}: minimum PWM duty exceeds maximum duty." }
                if ($null -ne $default -and $null -ne $minimum -and $null -ne $maximum -and ($default -lt $minimum -or $default -gt $maximum)) { Add-Error "${name}: default PWM duty is outside the configured limits." }
                if ($null -ne $safe -and $null -ne $minimum -and $null -ne $maximum -and ($safe -lt $minimum -or $safe -gt $maximum)) { Add-Error "${name}: safe PWM duty is outside the configured limits." }
            }
            'IoHwAbCaptureSignal' {
                $counts.Capture++
                Register-Signal $container $values
                [void](Read-UInt $values 'IoHwAbMcalChannelId' $name 0 65535)
                [void](Read-Enum $values 'IoHwAbCaptureMeasurement' $name @('IOHWAB_CAPTURE_PERIOD','IOHWAB_CAPTURE_HIGH_TIME','IOHWAB_CAPTURE_LOW_TIME','IOHWAB_CAPTURE_EDGE_COUNT'))
            }
            default { Add-Warning "Ignored unknown IoHwAb container definition: $type." }
        }
    }
    if ($generalCount -ne 1) { Add-Error "Exactly one IoHwAbGeneral container is required; found $generalCount." }
    if (($counts.Digital + $counts.Analog + $counts.Pwm + $counts.Capture) -eq 0) { Add-Warning 'No logical signals are configured; generation will create a valid empty runtime.' }
}

$reportDirectory = Join-Path $root 'Generated\report'
New-Item -ItemType Directory -Force -Path $reportDirectory | Out-Null
$reportPath = Join-Path $reportDirectory 'IoHwAbValidation.txt'
$report = @(
    'AUTOSAR Configurator - IoHwAb Validation',
    "Input: $Path",
    "Digital signals: $($counts.Digital)",
    "Analog signals: $($counts.Analog)",
    "PWM signals: $($counts.Pwm)",
    "Capture signals: $($counts.Capture)",
    "Errors: $($script:errors.Count)",
    "Warnings: $($script:warnings.Count)",
    ''
)
$report += $script:errors | ForEach-Object { "ERROR: $_" }
$report += $script:warnings | ForEach-Object { "WARN: $_" }
$report | Set-Content -LiteralPath $reportPath -Encoding UTF8

if ($script:errors.Count -eq 0) {
    Write-Host "PASS: IoHwAb configuration is valid. Digital=$($counts.Digital), Analog=$($counts.Analog), PWM=$($counts.Pwm), Capture=$($counts.Capture), Warnings=$($script:warnings.Count)." -ForegroundColor Green
    Write-Host "Report: $reportPath"
    exit 0
}
$script:errors | ForEach-Object { Write-Host "ERROR: $_" -ForegroundColor Red }
Write-Host "FAIL: IoHwAb configuration has $($script:errors.Count) error(s). Report: $reportPath" -ForegroundColor Red
exit 1
