param(
    [string]$Path = (Join-Path (Split-Path -Parent (Split-Path -Parent $PSScriptRoot)) 'Data\instance\Port_Template.arxml')
)

$ErrorActionPreference = 'Stop'
$errors = @()
$warnings = @()
$validModes = @(
    'PORT_PIN_MODE_ADC','PORT_PIN_MODE_CAN','PORT_PIN_MODE_DIO','PORT_PIN_MODE_DIO_GPT',
    'PORT_PIN_MODE_DIO_WDG','PORT_PIN_MODE_FLEXRAY','PORT_PIN_MODE_ICU','PORT_PIN_MODE_LIN',
    'PORT_PIN_MODE_MEM','PORT_PIN_MODE_PWM','PORT_PIN_MODE_SPI'
)

function Get-ChildText([System.Xml.XmlNode]$Node, [string]$Name) {
    $child = $Node.SelectSingleNode("./*[local-name()='$Name']")
    if ($null -eq $child) { return '' }
    return $child.InnerText.Trim()
}

function Get-LastSegment([string]$Value) {
    if ([string]::IsNullOrWhiteSpace($Value)) { return '' }
    return ($Value -split '/' | Where-Object { $_ })[-1]
}

function Get-Containers([System.Xml.XmlNode]$Parent, [string]$Definition) {
    return @($Parent.SelectNodes("./*[local-name()='CONTAINERS' or local-name()='SUB-CONTAINERS']/*[local-name()='ECUC-CONTAINER-VALUE']") |
        Where-Object { (Get-LastSegment (Get-ChildText $_ 'DEFINITION-REF')) -eq $Definition })
}

function Get-Parameters([System.Xml.XmlNode]$Container) {
    $result = @{}
    foreach ($value in $Container.SelectNodes("./*[local-name()='PARAMETER-VALUES']/*[local-name()='ECUC-NUMERICAL-PARAM-VALUE' or local-name()='ECUC-TEXTUAL-PARAM-VALUE']")) {
        $name = Get-LastSegment (Get-ChildText $value 'DEFINITION-REF')
        if (-not $result.ContainsKey($name)) { $result[$name] = @() }
        $result[$name] += (Get-ChildText $value 'VALUE')
    }
    return $result
}

function Get-RequiredSingle($Parameters, [string]$Name, [string]$Context) {
    if (-not $Parameters.ContainsKey($Name) -or @($Parameters[$Name]).Count -ne 1 -or [string]::IsNullOrWhiteSpace($Parameters[$Name][0])) {
        $script:errors += "$Context`: $Name requires exactly one value."
        return ''
    }
    return [string]$Parameters[$Name][0]
}

function Test-Boolean($Parameters, [string]$Name, [string]$Context) {
    $value = (Get-RequiredSingle $Parameters $Name $Context).ToLowerInvariant()
    if ($value -and $value -notin @('true','false','1','0')) {
        $script:errors += "$Context`: $Name has invalid Boolean value '$value'."
    }
}

if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
    Write-Host "PORT VALIDATION FAIL: file not found: $Path" -ForegroundColor Red
    exit 1
}

try { [xml]$document = Get-Content -LiteralPath $Path -Raw }
catch {
    Write-Host "PORT VALIDATION FAIL: invalid XML: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}

$modules = @($document.SelectNodes("//*[local-name()='ECUC-MODULE-CONFIGURATION-VALUES']") |
    Where-Object { (Get-ChildText $_ 'DEFINITION-REF') -eq '/AUTOSAR/EcucDefs/Port' })
if ($modules.Count -ne 1) {
    $errors += "Expected exactly one Port module; found $($modules.Count)."
}
else {
    $configSets = @(Get-Containers $modules[0] 'PortConfigSet')
    if ($configSets.Count -ne 1) {
        $errors += "Expected exactly one PortConfigSet; found $($configSets.Count)."
    }
    else {
        $containers = @(Get-Containers $configSets[0] 'PortContainer')
        if ($containers.Count -eq 0) { $errors += 'PortConfigSet requires at least one PortContainer.' }
        $pinIds = @{}
        foreach ($container in $containers) {
            $containerName = Get-ChildText $container 'SHORT-NAME'
            $context = "PortContainer '$containerName'"
            $parameters = Get-Parameters $container
            $countText = Get-RequiredSingle $parameters 'PortNumberOfPortPins' $context
            $pins = @(Get-Containers $container 'PortPin')
            $declaredCount = 0
            if ($countText -and (-not [int]::TryParse($countText, [ref]$declaredCount) -or $declaredCount -lt 1 -or $declaredCount -gt 65535)) {
                $errors += "$context`: PortNumberOfPortPins must be 1..65535."
            }
            elseif ($countText -and $declaredCount -ne $pins.Count) {
                $errors += "$context`: declares $declaredCount pins but contains $($pins.Count)."
            }
            if ($pins.Count -eq 0) { $errors += "$context requires at least one PortPin." }

            foreach ($pin in $pins) {
                $pinName = Get-ChildText $pin 'SHORT-NAME'
                $pinContext = "PortPin '$pinName'"
                $pinParameters = Get-Parameters $pin
                $direction = Get-RequiredSingle $pinParameters 'PortPinDirection' $pinContext
                if ($direction -and $direction -notin @('PORT_PIN_IN','PORT_PIN_OUT')) { $errors += "$pinContext`: invalid PortPinDirection '$direction'." }
                Test-Boolean $pinParameters 'PortPinDirectionChangeable' $pinContext
                $idText = Get-RequiredSingle $pinParameters 'PortPinId' $pinContext
                $pinId = 0
                if ($idText -and (-not [int]::TryParse($idText, [ref]$pinId) -or $pinId -lt 1 -or $pinId -gt 65535)) {
                    $errors += "$pinContext`: PortPinId must be 1..65535."
                }
                elseif ($idText -and $pinIds.ContainsKey($pinId)) { $errors += "$pinContext`: duplicate PortPinId $pinId." }
                elseif ($idText) { $pinIds[$pinId] = $pinName }

                $initialMode = Get-RequiredSingle $pinParameters 'PortPinInitialMode' $pinContext
                if ($initialMode -and $initialMode -notin $validModes) { $errors += "$pinContext`: invalid PortPinInitialMode '$initialMode'." }
                $level = Get-RequiredSingle $pinParameters 'PortPinLevelValue' $pinContext
                if ($level -and $level -notin @('PORT_PIN_LEVEL_HIGH','PORT_PIN_LEVEL_LOW')) { $errors += "$pinContext`: invalid PortPinLevelValue '$level'." }
                $modes = @($pinParameters['PortPinMode'])
                if ($modes.Count -eq 0) { $errors += "$pinContext`: at least one PortPinMode is required." }
                foreach ($mode in $modes) { if ($mode -notin $validModes) { $errors += "$pinContext`: invalid PortPinMode '$mode'." } }
                if (@($modes | Select-Object -Unique).Count -ne $modes.Count) { $errors += "$pinContext`: duplicate PortPinMode values." }
                if ($initialMode -and $initialMode -notin $modes) { $errors += "$pinContext`: PortPinInitialMode must also be present in PortPinMode." }
                Test-Boolean $pinParameters 'PortPinModeChangeable' $pinContext
            }
        }
    }

    $general = @(Get-Containers $modules[0] 'PortGeneral')
    if ($general.Count -ne 1) { $errors += "Expected exactly one PortGeneral; found $($general.Count)." }
    else {
        $generalParameters = Get-Parameters $general[0]
        foreach ($name in @('PortDevErrorDetect','PortSetPinDirectionApi','PortSetPinModeApi','PortVersionInfoApi')) {
            Test-Boolean $generalParameters $name 'PortGeneral'
        }
    }
}

$warnings += 'Verify PortPinId and alternate mode selections against the TC375 package and the selected Infineon MCAL/iLLD pin map.'
Write-Host "Port file: $Path"
Write-Host "Errors: $($errors.Count)"
Write-Host "Warnings: $($warnings.Count)"
$errors | ForEach-Object { Write-Host "ERROR: $_" -ForegroundColor Red }
$warnings | ForEach-Object { Write-Host "WARN: $_" -ForegroundColor Yellow }
if ($errors.Count -eq 0) { Write-Host 'PORT VALIDATION PASS' -ForegroundColor Green; exit 0 }
Write-Host 'PORT VALIDATION FAIL' -ForegroundColor Red
exit 1
