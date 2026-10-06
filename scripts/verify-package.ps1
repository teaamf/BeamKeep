#Requires -Version 7.0
param([string]$PackageDirectory = (Join-Path (Split-Path $PSScriptRoot) 'artifacts\package\BeamKeep'))
$ErrorActionPreference = 'Stop'
$manifest = @(Get-Content -LiteralPath (Join-Path $PackageDirectory 'SHA256SUMS.json') -Raw | ConvertFrom-Json)
$names = @{}
foreach ($entry in $manifest) {
    if (!$entry.file -or [IO.Path]::IsPathRooted($entry.file) -or $entry.file -match '(^|[\\/])\.\.([\\/]|$)|:' -or $entry.file -eq 'SHA256SUMS.json' -or $entry.Hash -notmatch '^[a-fA-F0-9]{64}$' -or $names.ContainsKey($entry.file)) { throw 'Invalid checksum manifest entry.' }
    $names[$entry.file] = $true
    $path = Join-Path $PackageDirectory $entry.file
    if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $entry.Hash) { throw "Checksum mismatch: $($entry.file)" }
}
$files = @(Get-ChildItem -LiteralPath $PackageDirectory -File -Recurse | Where-Object Name -ne 'SHA256SUMS.json')
if (!$files.Count -or $files.Count -ne $names.Count -or @($files | Where-Object { !$names.ContainsKey([IO.Path]::GetRelativePath($PackageDirectory, $_.FullName)) }).Count) { throw 'Package file inventory mismatch.' }
Write-Output "Verified $($files.Count) package file checksums. This verifies integrity, not release signing or approval."

