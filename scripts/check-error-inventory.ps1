$ErrorActionPreference = 'Stop'
# Characterization oracle for redesign Phase 1: every error code literal in product
# source has its own row in ERROR_CODE_INVENTORY.md, and every code a row lists still exists.
$root = Split-Path -Parent $PSScriptRoot
$inventoryPath = Join-Path $root 'docs\production-plan\ERROR_CODE_INVENTORY.md'
if (!(Test-Path -LiteralPath $inventoryPath)) { throw 'Error code inventory missing.' }

# Literals that match the code shape but are not error codes.
$notCodes = @('CSWINRT_USE_WINDOWS_UI_XAML_PROJECTIONS', 'TRUSTED_CONTEXTS', 'BEAMKEEP_DATA_DIR')

function Get-Sources([string]$relative, [string]$filter) {
    Get-ChildItem -LiteralPath (Join-Path $root $relative) -Recurse -File -Filter $filter |
        Where-Object { $_.FullName -notmatch '\\(bin|obj|node_modules|dist)\\' }
}

# Source codes. Known limit: codes need at least one underscore (none without one exist on
# 2026-11-16); single-word codes passed to BeamKeepException, a write result, or a
# RoutingDecision ReasonCode are also collected.
$found = [System.Collections.Generic.SortedSet[string]]::new([StringComparer]::Ordinal)
foreach ($file in (Get-Sources 'src' '*.cs')) {
    $text = Get-Content -LiteralPath $file.FullName -Raw
    foreach ($m in [regex]::Matches($text, '"([A-Z][A-Z0-9]*(?:_[A-Z0-9]+)+)"')) { [void]$found.Add($m.Groups[1].Value) }
    foreach ($m in [regex]::Matches($text, 'BeamKeepException\("([A-Z][A-Z0-9_]*)"\)|new\((?:Rejected|Unknown|Partial|Confirmed), "([A-Z][A-Z0-9_]*)"\)|ReasonCode:\s*"([A-Z][A-Z0-9_]*)"|Select\([^,]+,\s*"([A-Z][A-Z0-9_]*)"\)')) {
        $code = foreach ($g in 1..4) { if ($m.Groups[$g].Success) { $m.Groups[$g].Value; break } }
        [void]$found.Add($code)
    }
}
foreach ($file in (Get-Sources 'src\BeamKeep.Core' '*.cs')) {
    $text = Get-Content -LiteralPath $file.FullName -Raw
    foreach ($m in [regex]::Matches($text, '"((?:invalid|unknown)_[a-z_]+)"')) { [void]$found.Add($m.Groups[1].Value) }
}
foreach ($file in (Get-Sources 'extension\src' '*.ts')) {
    $text = Get-Content -LiteralPath $file.FullName -Raw
    foreach ($m in [regex]::Matches($text, "['""]([A-Z][A-Z0-9]*(?:_[A-Z0-9]+)+)['""]")) { [void]$found.Add($m.Groups[1].Value) }
}
foreach ($skip in $notCodes) { [void]$found.Remove($skip) }

# Inventory rows: every table row's first cell must name at least one backticked code.
$listed = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
$rows = 0
foreach ($line in (Get-Content -LiteralPath $inventoryPath)) {
    if ($line -notmatch '^\s*\|') { continue }
    $first = ($line.Trim().TrimStart('|') -split '\|')[0].Trim()
    if ($first -ceq 'Code' -or $first -match '^-+$') { continue }
    $codes = [regex]::Matches($first, '`([A-Za-z0-9_]+)`') | ForEach-Object { $_.Groups[1].Value }
    if (@($codes).Count -eq 0) { throw "Inventory table row has no code in its first column: $line" }
    foreach ($code in $codes) { [void]$listed.Add($code) }
    $rows++
}

$missing = @($found | Where-Object { !$listed.Contains($_) })
if ($missing.Count -gt 0) { throw "Error codes without their own ERROR_CODE_INVENTORY.md row: $($missing -join ', ')" }

# An upper-case code is current when its lower-case Core origin exists in source.
$stale = @($listed | Where-Object { !$found.Contains($_) -and !($_ -cmatch '^[A-Z0-9_]+$' -and $found.Contains($_.ToLowerInvariant())) })
if ($stale.Count -gt 0) { throw "Inventory lists codes no longer in source: $($stale -join ', ')" }

Write-Host "PASS error code inventory: $($found.Count) source codes, each with its own row; $rows rows, $($listed.Count) listed codes current"
