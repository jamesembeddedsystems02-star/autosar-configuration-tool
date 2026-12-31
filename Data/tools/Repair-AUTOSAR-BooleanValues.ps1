[CmdletBinding()]
param(
    [string]$Path = ""
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($Path)) {
    $Path = Join-Path $root 'instance'
}

if (Test-Path $Path -PathType Leaf) {
    $files = @(Get-Item $Path)
} elseif (Test-Path $Path -PathType Container) {
    $files = @(Get-ChildItem -LiteralPath $Path -Filter '*.arxml' -File -Recurse)
} else {
    throw "ARXML path not found: $Path"
}

$definitionFiles = @(
    (Join-Path $root 'bswmd\AUTOSAR_MOD_ECUConfigurationParameters.arxml'),
    (Join-Path $root 'targets\infineon\tc375\arxml\combined\TC375_MCAL_Starter.arxml')
) | Where-Object { Test-Path $_ }

# Build a set of AUTOSAR ECUC definition paths whose parameter type is BOOLEAN.
$boolDefs = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
foreach ($defFile in $definitionFiles) {
    try {
        [xml]$defXml = Get-Content -LiteralPath $defFile -Raw
        $ns = New-Object System.Xml.XmlNamespaceManager($defXml.NameTable)
        $ns.AddNamespace('a', 'http://autosar.org/schema/r4.0')
        foreach ($n in $defXml.SelectNodes('//a:ECUC-BOOLEAN-PARAM-DEF', $ns)) {
            $sn = $n.SelectSingleNode('a:SHORT-NAME', $ns)
            if ($sn -and $sn.InnerText) {
                # Walk ancestors and construct /SHORT-NAME path.
                $parts = New-Object System.Collections.Generic.List[string]
                $cur = $n.ParentNode
                while ($cur) {
                    if ($cur.LocalName -in @('ECUC-PARAM-CONF-CONTAINER-DEF','ECUC-MODULE-DEF','AR-PACKAGE')) {
                        $s = $cur.SelectSingleNode('a:SHORT-NAME', $ns)
                        if ($s -and $s.InnerText) { $parts.Insert(0, $s.InnerText) }
                    }
                    $cur = $cur.ParentNode
                }
                if ($parts.Count -gt 0) { [void]$boolDefs.Add('/' + ($parts -join '/') + '/' + $sn.InnerText) }
            }
        }
    } catch {
        Write-Warning "Could not inspect BSWMD '$defFile': $($_.Exception.Message)"
    }
}

$changed = 0
$converted = 0
foreach ($file in $files) {
    try {
        [xml]$xml = Get-Content -LiteralPath $file.FullName -Raw
        $ns = New-Object System.Xml.XmlNamespaceManager($xml.NameTable)
        $ns.AddNamespace('a', 'http://autosar.org/schema/r4.0')
        $dirty = $false

        foreach ($pv in @($xml.SelectNodes('//a:ECUC-TEXTUAL-PARAM-VALUE', $ns))) {
            $dr = $pv.SelectSingleNode('a:DEFINITION-REF', $ns)
            $val = $pv.SelectSingleNode('a:VALUE', $ns)
            if (-not $dr -or -not $val) { continue }
            if (-not $boolDefs.Contains($dr.InnerText)) { continue }
            $normalized = $val.InnerText.Trim().ToLowerInvariant()
            if ($normalized -notin @('0','1','false','true')) { continue }

            $num = $xml.CreateElement('ECUC-NUMERICAL-PARAM-VALUE', $xml.DocumentElement.NamespaceURI)
            while ($pv.Attributes.Count -gt 0) { $num.SetAttribute($pv.Attributes[0].Name, $pv.Attributes[0].Value) }
            foreach ($child in @($pv.ChildNodes)) { $num.AppendChild($xml.ImportNode($child, $true)) | Out-Null }
            $num.SelectSingleNode('a:VALUE', $ns).InnerText = if ($normalized -in @('1','true')) { 'true' } else { 'false' }
            $pv.ParentNode.ReplaceChild($num, $pv) | Out-Null
            $dirty = $true
            $converted++
        }

        if ($dirty) {
            Copy-Item -LiteralPath $file.FullName -Destination ($file.FullName + '.pre-boolean-repair.bak') -Force
            $xml.Save($file.FullName)
            $changed++
            Write-Host "REPAIRED $($file.FullName)"
        }
    } catch {
        Write-Warning "Could not repair '$($file.FullName)': $($_.Exception.Message)"
    }
}

Write-Host "Boolean repair complete. Files changed: $changed; values converted: $converted"
