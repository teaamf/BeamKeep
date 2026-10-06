param(
    [Parameter(Mandatory = $true)][string]$WorkspaceRoot,
    [Parameter(Mandatory = $true)][string]$PackageRoot,
    [Parameter(Mandatory = $true)][string]$ReleaseRoot,
    [Parameter(Mandatory = $true)][string]$VerifierScript
)
$ErrorActionPreference = 'Stop'

function Get-FullPath([string]$Path) {
    return [IO.Path]::GetFullPath($Path).TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar)
}

function Assert-ChildOf([string]$Path, [string]$Parent, [string]$Label) {
    $full = Get-FullPath $Path
    $parentFull = Get-FullPath $Parent
    if (!$full.StartsWith($parentFull + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
        throw "$Label is outside the workspace."
    }
    return $full
}

$workspace = Get-FullPath $WorkspaceRoot
$packageRoot = Assert-ChildOf $PackageRoot $workspace 'Package root'
$releaseRoot = Assert-ChildOf $ReleaseRoot $workspace 'Release root'
$verifier = Assert-ChildOf $VerifierScript $workspace 'Package verifier'
$packageStage = Join-Path $packageRoot '.BeamKeep.staging'
$packageFinal = Join-Path $packageRoot 'BeamKeep'
$packagePrevious = Join-Path $packageRoot '.BeamKeep.previous'
$installerStage = Join-Path $releaseRoot '.BeamKeep-Setup.staging.exe'
$installerFinal = Join-Path $releaseRoot 'BeamKeep-Setup.exe'
$installerPrevious = Join-Path $releaseRoot '.BeamKeep-Setup.previous.exe'

foreach ($target in @($packageRoot, $releaseRoot)) {
    if (!(Test-Path -LiteralPath $target -PathType Container)) { throw "Artifact directory is missing: $target" }
    $attributes = [IO.File]::GetAttributes($target)
    if (($attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw "Artifact directory cannot be a reparse point: $target" }
}
foreach ($target in @($packageStage, $packageFinal, $packagePrevious)) {
    if ((Get-FullPath (Split-Path -Parent $target)) -cne $packageRoot) { throw 'Package target is not a direct child of its package directory.' }
}
foreach ($target in @($installerStage, $installerFinal, $installerPrevious)) {
    if ((Get-FullPath (Split-Path -Parent $target)) -cne $releaseRoot) { throw 'Installer target is not a direct child of its release directory.' }
}

if (!(Test-Path -LiteralPath $packageStage -PathType Container)) { throw 'Verified package staging directory is missing.' }
if (!(Test-Path -LiteralPath $installerStage -PathType Leaf)) { throw 'Staged installer is missing.' }
if (Test-Path -LiteralPath $packagePrevious) { throw "Recovery package backup already exists; inspect before retrying: $packagePrevious" }
if (Test-Path -LiteralPath $installerPrevious) { throw "Recovery installer backup already exists; inspect before retrying: $installerPrevious" }
if ((Test-Path -LiteralPath $packageFinal) -and !(Test-Path -LiteralPath $packageFinal -PathType Container)) { throw "Package output is not a directory: $packageFinal" }
if ((Test-Path -LiteralPath $installerFinal) -and !(Test-Path -LiteralPath $installerFinal -PathType Leaf)) { throw "Installer output is not a file: $installerFinal" }

& $verifier -PackageDirectory $packageStage

$packageBackedUp = $false
$installerBackedUp = $false
$packagePromoted = $false
$installerPromoted = $false
try {
    if (Test-Path -LiteralPath $packageFinal) {
        Move-Item -LiteralPath $packageFinal -Destination $packagePrevious
        $packageBackedUp = $true
    }
    if (Test-Path -LiteralPath $installerFinal) {
        Move-Item -LiteralPath $installerFinal -Destination $installerPrevious
        $installerBackedUp = $true
    }

    Move-Item -LiteralPath $packageStage -Destination $packageFinal
    $packagePromoted = $true
    Move-Item -LiteralPath $installerStage -Destination $installerFinal
    $installerPromoted = $true

    & $verifier -PackageDirectory $packageFinal
    if (!(Test-Path -LiteralPath $installerFinal -PathType Leaf)) { throw 'Promoted installer is missing.' }
} catch {
    $promotionFailure = $_.Exception.Message
    $rollbackFailures = [Collections.Generic.List[string]]::new()

    if ($installerPromoted -and (Test-Path -LiteralPath $installerFinal)) {
        try { Remove-Item -LiteralPath $installerFinal -Force -ErrorAction Stop }
        catch { $rollbackFailures.Add("Could not remove promoted installer: $($_.Exception.Message)") }
    }
    if ($packagePromoted -and (Test-Path -LiteralPath $packageFinal)) {
        try { Remove-Item -LiteralPath $packageFinal -Recurse -Force -ErrorAction Stop }
        catch { $rollbackFailures.Add("Could not remove promoted package: $($_.Exception.Message)") }
    }

    if ($packageBackedUp -and (Test-Path -LiteralPath $packagePrevious)) {
        if (Test-Path -LiteralPath $packageFinal) { $rollbackFailures.Add("Package output blocks backup restoration: $packageFinal") }
        else {
            try { Move-Item -LiteralPath $packagePrevious -Destination $packageFinal -ErrorAction Stop }
            catch { $rollbackFailures.Add("Could not restore package backup: $($_.Exception.Message)") }
        }
    }
    if ($installerBackedUp -and (Test-Path -LiteralPath $installerPrevious)) {
        if (Test-Path -LiteralPath $installerFinal) { $rollbackFailures.Add("Installer output blocks backup restoration: $installerFinal") }
        else {
            try { Move-Item -LiteralPath $installerPrevious -Destination $installerFinal -ErrorAction Stop }
            catch { $rollbackFailures.Add("Could not restore installer backup: $($_.Exception.Message)") }
        }
    }

    $recoveryPaths = @($packagePrevious, $installerPrevious) | Where-Object { Test-Path -LiteralPath $_ }
    $detail = if ($rollbackFailures.Count) { " Rollback needs attention: $([string]::Join('; ', $rollbackFailures))." } else { ' Previous outputs were restored.' }
    if ($recoveryPaths.Count) { $detail += " Recovery backups: $([string]::Join(', ', $recoveryPaths))." }
    throw "Release pair promotion failed: $promotionFailure.$detail"
}

# Both new artifacts are live and the package verifies. Old backups are now
# disposable; cleanup failure leaves a clearly named recovery copy and does
# not turn a valid matched pair into a reported failed release.
foreach ($backup in @($packagePrevious, $installerPrevious)) {
    if (Test-Path -LiteralPath $backup) {
        try { Remove-Item -LiteralPath $backup -Recurse -Force -ErrorAction Stop }
        catch { Write-Warning "New package and installer are valid, but old release backup remains at ${backup}: $($_.Exception.Message)" }
    }
}

Write-Output 'Promoted the verified package and matching installer.'
