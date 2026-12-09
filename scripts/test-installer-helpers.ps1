# Tests installer helper scripts under Windows PowerShell 5.1 (the exact runtime
# invoked by installer/BeamKeep.nsi), using isolated temporary directories only.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$ps51 = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
if (!(Test-Path -LiteralPath $ps51 -PathType Leaf)) { throw "Windows PowerShell 5.1 not found at $ps51" }

$checkInstallPath = Join-Path $PSScriptRoot 'check-install-path.ps1'
$checkUninstallReady = Join-Path $PSScriptRoot 'check-uninstall-ready.ps1'

$work = Join-Path ([IO.Path]::GetTempPath()) ('beamkeep-helper-test-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $work -Force | Out-Null
try {
    $dirList = Join-Path $work 'dirs.txt'
    $fileList = Join-Path $work 'files.json'
    [IO.File]::WriteAllText($dirList, "Extension`r`n", [Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText($fileList, '[{"file":"BeamKeep.Host.exe"},{"file":"Extension\\manifest.json"}]', [Text.UTF8Encoding]::new($false))

    function Invoke-Ps51([string]$Script, [string[]]$ScriptArgs) {
        & $ps51 -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $Script @ScriptArgs | Out-Null
        return $LASTEXITCODE
    }

    function New-Junction([string]$Link, [string]$Target) {
        $null = & cmd.exe /c mklink /J "`"$Link`"" "`"$Target`"" 2>&1
        if ($LASTEXITCODE -ne 0) { throw "Failed to create junction $Link -> $Target" }
    }

    $target = Join-Path $work 'junction-target'
    New-Item -ItemType Directory -Path $target -Force | Out-Null

    # 1. Clean install directory
    $cleanDir = Join-Path $work 'clean\BeamKeep'
    New-Item -ItemType Directory -Path (Join-Path $cleanDir 'Extension') -Force | Out-Null
    [IO.File]::WriteAllText((Join-Path $cleanDir 'BeamKeep.Host.exe'), 'stub')
    [IO.File]::WriteAllText((Join-Path $cleanDir 'Extension\manifest.json'), '{}')
    $code = Invoke-Ps51 $checkInstallPath @('-InstallDirectory', $cleanDir, '-DirectoryListPath', $dirList, '-FileListPath', $fileList)
    if ($code -ne 0) { throw "Expected exit 0 for clean install dir, got $code" }
    Write-Output 'PASS PS 5.1 check-install-path accepts clean directory'

    # 2. Direct junction as install directory
    $directJunction = Join-Path $work 'direct-junction'
    New-Junction $directJunction $target
    $code = Invoke-Ps51 $checkInstallPath @('-InstallDirectory', $directJunction, '-DirectoryListPath', $dirList, '-FileListPath', $fileList)
    if ($code -ne 10) { throw "Expected exit 10 for direct junction install dir, got $code" }
    Write-Output 'PASS PS 5.1 check-install-path refuses direct junction'

    # 3. Ancestor junction above install directory
    $ancestorJunction = Join-Path $work 'ancestor-junction'
    New-Junction $ancestorJunction $target
    $nestedUnderAncestor = Join-Path $ancestorJunction 'Programs\BeamKeep'
    $code = Invoke-Ps51 $checkInstallPath @('-InstallDirectory', $nestedUnderAncestor, '-DirectoryListPath', $dirList, '-FileListPath', $fileList)
    if ($code -ne 10) { throw "Expected exit 10 for ancestor junction install dir, got $code" }
    Write-Output 'PASS PS 5.1 check-install-path refuses ancestor junction'

    # 4. Package subdirectory junction (Extension)
    $subJunctionDir = Join-Path $work 'sub-junction\BeamKeep'
    New-Item -ItemType Directory -Path $subJunctionDir -Force | Out-Null
    New-Junction (Join-Path $subJunctionDir 'Extension') $target
    $code = Invoke-Ps51 $checkInstallPath @('-InstallDirectory', $subJunctionDir, '-DirectoryListPath', $dirList, '-FileListPath', $fileList)
    if ($code -ne 10) { throw "Expected exit 10 for Extension junction, got $code" }
    Write-Output 'PASS PS 5.1 check-install-path refuses package subdir junction'

    # 5. Uninstall-ready clean directory
    $code = Invoke-Ps51 $checkUninstallReady @('-InstallDirectory', $cleanDir, '-FileListPath', $fileList)
    if ($code -ne 0) { throw "Expected exit 0 for clean uninstall dir, got $code" }
    Write-Output 'PASS PS 5.1 check-uninstall-ready accepts clean unlocked directory'

    # 6. Uninstall-ready direct junction
    $code = Invoke-Ps51 $checkUninstallReady @('-InstallDirectory', $directJunction, '-FileListPath', $fileList)
    if ($code -ne 13) { throw "Expected exit 13 for direct junction uninstall dir, got $code" }
    Write-Output 'PASS PS 5.1 check-uninstall-ready refuses direct junction'

    # 7. Uninstall-ready ancestor junction
    $code = Invoke-Ps51 $checkUninstallReady @('-InstallDirectory', $nestedUnderAncestor, '-FileListPath', $fileList)
    if ($code -ne 13) { throw "Expected exit 13 for ancestor junction uninstall dir, got $code" }
    Write-Output 'PASS PS 5.1 check-uninstall-ready refuses ancestor junction'

    # 8. Uninstall-ready locked file
    $lock = [IO.File]::Open((Join-Path $cleanDir 'BeamKeep.Host.exe'), [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::None)
    try {
        $code = Invoke-Ps51 $checkUninstallReady @('-InstallDirectory', $cleanDir, '-FileListPath', $fileList)
        if ($code -ne 12) { throw "Expected exit 12 for locked file, got $code" }
        Write-Output 'PASS PS 5.1 check-uninstall-ready returns 12 for locked file'
    } finally { $lock.Dispose() }

    $backupScript = Join-Path $PSScriptRoot 'manage-upgrade-backup.ps1'
    $backupDir = Join-Path $cleanDir '.BeamKeepUpgradeBackup'
    $sameName = Join-Path $cleanDir 'mscordaccore_amd64_amd64_10.0.1226.42308.dll'
    $userData = 'Unrelated content with the retired runtime filename.'
    [IO.File]::WriteAllText($sameName, $userData)
    foreach ($operation in @('Prepare','Commit')) {
        $code = Invoke-Ps51 $backupScript @('-Operation', $operation, '-InstallDirectory', $cleanDir, '-FileListPath', $fileList, '-BackupDirectory', $backupDir)
        if ($code -ne 0) { throw "Expected upgrade backup $operation to return 0, got $code" }
    }
    if ([IO.File]::ReadAllText($sameName) -cne $userData -or (Test-Path -LiteralPath $backupDir)) {
        throw 'Upgrade cleanup changed an unrelated file sharing the retired filename or left the backup behind.'
    }
    Write-Output 'PASS PS 5.1 upgrade cleanup preserves a modified file with the retired runtime filename'
} finally {
    if (Test-Path -LiteralPath $work) {
        # Remove junctions cleanly before recursive delete
        Get-ChildItem -LiteralPath $work -Force -ErrorAction SilentlyContinue | Where-Object { ($_.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0 } | ForEach-Object { $_.Delete() }
        $subJ = Join-Path $work 'sub-junction\BeamKeep\Extension'
        if (Test-Path -LiteralPath $subJ) { (Get-Item -LiteralPath $subJ -Force).Delete() }
        Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue
    }
}
