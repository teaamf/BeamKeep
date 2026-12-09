# Verifies docs/REQUIREMENTS_LEDGER.md against the test sources: every cited check must
# still exist, and every Supported or Partial requirement must cite at least one check.
# Runs on Windows PowerShell 5.1 and PowerShell 7. It reads files only.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$ledger = Join-Path $root 'docs\REQUIREMENTS_LEDGER.md'
$sources = @(Get-ChildItem -LiteralPath (Join-Path $root 'tests') -Recurse -Filter '*.cs' | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' }) +
    @(Get-ChildItem -LiteralPath (Join-Path $root 'extension\test') -Filter '*.mjs') +
    @(Get-Item -LiteralPath (Join-Path $PSScriptRoot 'test-installer-helpers.ps1'))
$corpus = ($sources | ForEach-Object { [IO.File]::ReadAllText($_.FullName) }) -join "`n"
$problems = New-Object System.Collections.Generic.List[string]
$ids = @{}
$cited = 0
foreach ($line in [IO.File]::ReadAllLines($ledger)) {
    if ($line -notmatch '^\| ([A-Z][0-9]+) \|') { continue }
    $id = $Matches[1]
    if ($ids.ContainsKey($id)) { $problems.Add("$id appears more than once"); continue }
    $ids[$id] = $true
    $cells = $line.Trim().Trim('|').Split('|')
    if ($cells.Count -ne 5) { $problems.Add("$id does not have five columns"); continue }
    $status = $cells[4].Trim()
    if (@('Supported', 'Partial', 'Open') -notcontains $status) { $problems.Add("$id has unknown status '$status'"); continue }
    $names = @([regex]::Matches($cells[2], '`([^`]+)`') | ForEach-Object { $_.Groups[1].Value })
    if ($status -ne 'Open' -and $names.Count -eq 0) { $problems.Add("$id is $status but cites no check") }
    foreach ($name in $names) {
        $cited++
        # A trailing * cites a check whose name is built from this literal prefix.
        $prefix = $name.EndsWith('*')
        $text = if ($prefix) { $name.Substring(0, $name.Length - 1) } else { $name }
        $found = $corpus.Contains('"' + $text + $(if ($prefix) { '' } else { '"' })) -or
            $corpus.Contains("'" + $text + $(if ($prefix) { '' } else { "'" }))
        if (!$found) { $problems.Add("$id cites a check that no longer exists: $name") }
    }
}
if ($ids.Count -eq 0) { $problems.Add('No ledger rows found.') }
if ($problems.Count -gt 0) {
    $problems | ForEach-Object { Write-Output "LEDGER $_" }
    throw "Requirements ledger check failed with $($problems.Count) problem(s)."
}
Write-Output "PASS requirements ledger: $($ids.Count) requirements, $cited cited checks found in test sources"
