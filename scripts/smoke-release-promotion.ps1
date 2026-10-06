#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath (Split-Path $PSScriptRoot -Parent)
$workspace = $PSScriptRoot | Split-Path -Parent
$fixtureRoot = Join-Path $workspace ('artifacts\promotion-smoke\BeamKeep-' + [Guid]::NewGuid().ToString('N'))
$packageRoot = Join-Path $fixtureRoot 'package'
$releaseRoot = Join-Path $fixtureRoot 'release'
$packageFinal = Join-Path $packageRoot 'BeamKeep'
$packageStage = Join-Path $packageRoot '.BeamKeep.staging'
$installerFinal = Join-Path $releaseRoot 'BeamKeep-Setup.exe'
$installerStage = Join-Path $releaseRoot '.BeamKeep-Setup.staging.exe'
$helper = Join-Path $workspace 'scripts\promote-release.ps1'
$verifier = Join-Path $workspace 'scripts\verify-package.ps1'
$resolvedArtifacts = [IO.Path]::GetFullPath((Join-Path $workspace 'artifacts')) + [IO.Path]::DirectorySeparatorChar
if (![IO.Path]::GetFullPath($fixtureRoot).StartsWith($resolvedArtifacts, [StringComparison]::OrdinalIgnoreCase)) { throw 'Promotion smoke fixture escaped artifacts.' }

function Write-TestPackage([string]$Path, [string]$Text) {
    New-Item -ItemType Directory -Path $Path -Force | Out-Null
    $readme = Join-Path $Path 'README.txt'
    [IO.File]::WriteAllText($readme, $Text, [Text.UTF8Encoding]::new($false))
    $entry = [ordered]@{ file = 'README.txt'; Hash = (Get-FileHash -LiteralPath $readme -Algorithm SHA256).Hash.ToLowerInvariant() }
    ConvertTo-Json -InputObject @($entry) -Depth 4 | Set-Content -LiteralPath (Join-Path $Path 'SHA256SUMS.json') -Encoding utf8NoBOM
}

try {
    New-Item -ItemType Directory -Path $packageRoot, $releaseRoot -Force | Out-Null
    Write-TestPackage $packageFinal 'previous package'
    Write-TestPackage $packageStage 'new package'
    [IO.File]::WriteAllText($installerFinal, 'previous installer', [Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText($installerStage, 'new installer', [Text.UTF8Encoding]::new($false))

    $heldInstaller = [IO.File]::Open($installerStage, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::Read)
    try {
        $promotionFailed = $false
        try {
            & $helper -WorkspaceRoot $workspace -PackageRoot $packageRoot -ReleaseRoot $releaseRoot -VerifierScript $verifier
        } catch {
            if ($_.Exception.Message -notmatch 'Release pair promotion failed') { throw }
            $promotionFailed = $true
        }
        if (!$promotionFailed) { throw 'Promotion unexpectedly succeeded while its installer staging file was held without delete sharing.' }
    } finally { $heldInstaller.Dispose() }

    if ([IO.File]::ReadAllText((Join-Path $packageFinal 'README.txt')) -cne 'previous package') { throw 'Failed pair promotion did not restore the old package.' }
    if ([IO.File]::ReadAllText($installerFinal) -cne 'previous installer') { throw 'Failed pair promotion did not restore the old installer.' }
    if ((Test-Path -LiteralPath (Join-Path $packageRoot '.BeamKeep.previous')) -or (Test-Path -LiteralPath (Join-Path $releaseRoot '.BeamKeep-Setup.previous.exe'))) { throw 'Failed pair promotion left an unexpected backup after successful rollback.' }
    & $verifier -PackageDirectory $packageFinal
    Write-Output 'PASS failed installer promotion restores the matching previous package and installer'

    Remove-Item -LiteralPath $installerFinal -Force
    Write-TestPackage $packageStage 'next package'
    [IO.File]::WriteAllText($installerStage, 'next installer', [Text.UTF8Encoding]::new($false))
    & $helper -WorkspaceRoot $workspace -PackageRoot $packageRoot -ReleaseRoot $releaseRoot -VerifierScript $verifier
    if ([IO.File]::ReadAllText((Join-Path $packageFinal 'README.txt')) -cne 'next package' -or [IO.File]::ReadAllText($installerFinal) -cne 'next installer') { throw 'Successful pair promotion did not leave matching new artifacts.' }
    if ((Test-Path -LiteralPath (Join-Path $packageRoot '.BeamKeep.previous')) -or (Test-Path -LiteralPath (Join-Path $releaseRoot '.BeamKeep-Setup.previous.exe'))) { throw 'Successful pair promotion retained old backups.' }
    Write-Output 'PASS successful release promotion publishes and verifies both new artifacts'
} finally {
    if (Test-Path -LiteralPath $fixtureRoot) {
        $resolvedFixture = [IO.Path]::GetFullPath($fixtureRoot)
        if (!$resolvedFixture.StartsWith($resolvedArtifacts, [StringComparison]::OrdinalIgnoreCase)) { throw 'Refusing to clean a fixture outside artifacts.' }
        Remove-Item -LiteralPath $resolvedFixture -Recurse -Force
    }
}
