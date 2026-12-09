param(
    [Parameter(Mandatory=$true)][ValidateSet('Prepare','Rollback','Commit')][string]$Operation,
    [Parameter(Mandatory=$true)][string]$InstallDirectory,
    [Parameter(Mandatory=$true)][string]$FileListPath,
    [Parameter(Mandatory=$true)][string]$BackupDirectory
)
$ErrorActionPreference = 'Stop'

function Get-ExistingItem([string]$Path) {
    return Get-Item -LiteralPath $Path -Force -ErrorAction SilentlyContinue
}

function Get-RegularFileSha256([string]$Path) {
    $item = Get-ExistingItem $Path
    if (!$item -or ($item.Attributes -band ([IO.FileAttributes]::Directory -bor [IO.FileAttributes]::ReparsePoint))) {
        return $null
    }
    $sha256 = [Security.Cryptography.SHA256]::Create()
    try {
        $stream = [IO.File]::Open($Path, 'Open', 'Read', 'None')
        try { return [BitConverter]::ToString($sha256.ComputeHash($stream)).Replace('-', '') }
        finally { $stream.Dispose() }
    } finally { $sha256.Dispose() }
}

function Get-SafeTarget([string]$Relative) {
    if ([string]::IsNullOrWhiteSpace($Relative) -or [IO.Path]::IsPathRooted($Relative) -or $Relative.Contains(':')) { throw 'Invalid package path.' }
    $parts = $Relative -split '[\\/]'
    if (@($parts | Where-Object { $_ -eq '' -or $_ -eq '.' -or $_ -eq '..' }).Count -gt 0) { throw 'Invalid package path.' }
    if ($parts[0] -ieq '.BeamKeepUpgradeBackup') { throw 'Package uses the reserved upgrade-backup path.' }
    $target = $root
    foreach ($part in $parts) { $target = [IO.Path]::Combine($target, $part) }
    $full = [IO.Path]::GetFullPath($target)
    if (!$full.StartsWith($root + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Package path escaped the install root.' }
    return $full
}

function Get-RelativeUnderRoot([string]$Path) {
    $full = [IO.Path]::GetFullPath($Path).TrimEnd([char]92)
    if ([string]::Equals($full, $root, [StringComparison]::OrdinalIgnoreCase)) { return '.' }
    $prefix = $root + [IO.Path]::DirectorySeparatorChar
    if (!$full.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'A package path is outside the install root.' }
    return $full.Substring($prefix.Length)
}

function Assert-RegularParents([string]$Target, [bool]$CreateMissing) {
    $parent = [IO.Path]::GetDirectoryName($Target)
    $relative = Get-RelativeUnderRoot $parent
    $current = $root
    foreach ($part in ($relative -split '[\\/]')) {
        if ([string]::IsNullOrWhiteSpace($part) -or $part -eq '.') { continue }
        $current = [IO.Path]::Combine($current, $part)
        $item = Get-ExistingItem $current
        if ($null -eq $item) {
            if (!$CreateMissing) { return }
            [IO.Directory]::CreateDirectory($current) | Out-Null
            continue
        }
        if (($item.Attributes -band [IO.FileAttributes]::Directory) -eq 0 -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw "A package directory is unsafe: $current" }
    }
}

try {
    $createdBackup = $false
    if ([string]::IsNullOrWhiteSpace($InstallDirectory) -or ![IO.Path]::IsPathRooted($InstallDirectory)) { exit 10 }
    $root = [IO.Path]::GetFullPath($InstallDirectory).TrimEnd([char]92)
    $backup = [IO.Path]::GetFullPath($BackupDirectory).TrimEnd([char]92)
    $expectedBackup = [IO.Path]::Combine($root, '.BeamKeepUpgradeBackup')
    if (![string]::Equals($backup, $expectedBackup, [StringComparison]::OrdinalIgnoreCase)) { exit 10 }

    if ($Operation -eq 'Prepare') {
        if ($null -ne (Get-ExistingItem $backup)) { exit 10 }
        $json = [IO.File]::ReadAllText($FileListPath)
        $parsed = ConvertFrom-Json -InputObject $json
        $fileEntries = @($parsed)
        if ($fileEntries.Count -eq 1 -and $fileEntries[0].file -is [array]) {
            $fileEntries = @($fileEntries[0].file | ForEach-Object { [pscustomobject]@{ file = $_ } })
        }
        if ($fileEntries.Count -eq 0) { exit 10 }
        if (@($fileEntries | Where-Object { $_.file -isnot [string] -or @($_.PSObject.Properties).Count -ne 1 }).Count -gt 0) { exit 10 }
        $relativeFiles = @($fileEntries | ForEach-Object { [string]$_.file }) + @('write-native-host-manifest.ps1', 'com.beamkeep.host.json')
        $seen = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
        $missingDirectories = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
        $inventory = @()
        foreach ($relative in $relativeFiles) {
            $target = Get-SafeTarget $relative
            if (!$seen.Add($relative)) { continue }
            $parentRelative = Get-RelativeUnderRoot ([IO.Path]::GetDirectoryName($target))
            $currentDirectory = $root
            foreach ($part in ($parentRelative -split '[\\/]')) {
                if ([string]::IsNullOrWhiteSpace($part) -or $part -eq '.') { continue }
                $currentDirectory = [IO.Path]::Combine($currentDirectory, $part)
                $directoryItem = Get-ExistingItem $currentDirectory
                if ($null -eq $directoryItem) {
                    [void]$missingDirectories.Add((Get-RelativeUnderRoot $currentDirectory))
                } elseif (($directoryItem.Attributes -band [IO.FileAttributes]::Directory) -eq 0 -or ($directoryItem.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
                    throw "A package directory is unsafe: $currentDirectory"
                }
            }
            $existing = Get-ExistingItem $target
            if ($null -ne $existing) {
                Assert-RegularParents $target $false
                if (($existing.Attributes -band [IO.FileAttributes]::Directory) -ne 0 -or ($existing.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw "A package file is unsafe: $target" }
            }
            $inventory += [ordered]@{ file=$relative; existed=($null -ne $existing) }
        }

        [IO.Directory]::CreateDirectory($backup) | Out-Null
        $createdBackup = $true
        foreach ($entry in $inventory) {
            if (!$entry.existed) { continue }
            $source = Get-SafeTarget ([string]$entry.file)
            $copy = [IO.Path]::GetFullPath([IO.Path]::Combine($backup, [string]$entry.file))
            if (!$copy.StartsWith($backup + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Backup path escaped its reserved directory.' }
            $copyParent = [IO.Path]::GetDirectoryName($copy)
            [IO.Directory]::CreateDirectory($copyParent) | Out-Null
            [IO.File]::Copy($source, $copy, $false)
        }
        $backupInventory = [ordered]@{ files=@($inventory); missingDirectories=@($missingDirectories) }
        $inventoryJson = ConvertTo-Json -InputObject $backupInventory -Depth 4
        [IO.File]::WriteAllText((Join-Path $backup 'inventory.json'), $inventoryJson, [Text.UTF8Encoding]::new($false))
        exit 0
    }

    $backupItem = Get-ExistingItem $backup
    if ($null -eq $backupItem -or ($backupItem.Attributes -band [IO.FileAttributes]::Directory) -eq 0 -or ($backupItem.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { exit 13 }
    $backupReparse = @(Get-ChildItem -LiteralPath $backup -Force -Recurse | Where-Object { ($_.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0 })
    if ($backupReparse.Count -gt 0) { exit 13 }

    if ($Operation -eq 'Rollback') {
        $inventoryPath = Join-Path $backup 'inventory.json'
        if (!(Test-Path -LiteralPath $inventoryPath -PathType Leaf)) { exit 13 }
        $backupInventory = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText($inventoryPath))
        $inventory = @($backupInventory.files)
        if ($inventory.Count -eq 0 -or $null -eq $backupInventory.missingDirectories) { exit 13 }
        foreach ($entry in $inventory) {
            $target = Get-SafeTarget ([string]$entry.file)
            Assert-RegularParents $target ([bool]$entry.existed)
            $existing = Get-ExistingItem $target
            if ($null -ne $existing -and (($existing.Attributes -band [IO.FileAttributes]::Directory) -ne 0 -or ($existing.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0)) { throw "A package file became unsafe during rollback: $target" }
            if ([bool]$entry.existed) {
                $copy = [IO.Path]::GetFullPath([IO.Path]::Combine($backup, [string]$entry.file))
                if (!$copy.StartsWith($backup + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase) -or !(Test-Path -LiteralPath $copy -PathType Leaf)) { throw 'An upgrade backup file is missing.' }
                [IO.File]::Copy($copy, $target, $true)
            } elseif ($null -ne $existing) {
                [IO.File]::Delete($target)
            }
        }
        $directoriesToRemove = @($backupInventory.missingDirectories | Sort-Object { ([string]$_ -split '[\\/]').Count } -Descending)
        foreach ($relativeDirectory in $directoriesToRemove) {
            $directory = Get-SafeTarget ([string]$relativeDirectory + '\.beamkeep-rollback-marker')
            $directory = [IO.Path]::GetDirectoryName($directory)
            $item = Get-ExistingItem $directory
            if ($null -eq $item) { continue }
            if (($item.Attributes -band [IO.FileAttributes]::Directory) -eq 0 -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw "A package directory became unsafe during rollback: $directory" }
            if (@(Get-ChildItem -LiteralPath $directory -Force).Count -eq 0) { [IO.Directory]::Delete($directory, $false) }
        }
    }

    if ($Operation -eq 'Commit') {
        # This DAC was shipped by the verified .NET 10.0.12 BeamKeep alpha.
        # Retire only that exact file and keep anything modified or unrecognized.
        $retiredName = 'mscordaccore_amd64_amd64_10.0.1226.42308.dll'
        $retiredHash = '86C29A7B945525135DE16C3DCB71E3B8517848C459CBB21395B352D4E6BBA09C'
        $retiredPath = Get-SafeTarget $retiredName
        $retired = Get-ExistingItem $retiredPath
        if ($retired -and ($retired.Attributes -band ([IO.FileAttributes]::Directory -bor [IO.FileAttributes]::ReparsePoint)) -eq 0) {
            $publishedFiles = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText($FileListPath))
            if ($publishedFiles.file -inotcontains $retiredName) {
                for ($directory = [IO.DirectoryInfo]::new($root); $null -ne $directory; $directory = $directory.Parent) {
                    if (([IO.File]::GetAttributes($directory.FullName) -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
                        throw 'An install directory is redirected during upgrade cleanup.'
                    }
                }
                if ((Get-RegularFileSha256 $retiredPath) -ceq $retiredHash) {
                    $retiredBackup = [IO.Path]::Combine($backup, $retiredName)
                    [IO.File]::Move($retiredPath, $retiredBackup)
                    if ((Get-RegularFileSha256 $retiredBackup) -cne $retiredHash) {
                        [IO.File]::Move($retiredBackup, $retiredPath)
                        throw 'The retired runtime file changed during upgrade cleanup.'
                    }
                }
            }
        }
    }

    Remove-Item -LiteralPath $backup -Recurse -Force
    exit 0
} catch {
    [Console]::Error.WriteLine($_.Exception.Message)
    if ($Operation -eq 'Prepare') {
        if ($createdBackup -and $null -ne (Get-ExistingItem $backup)) {
            try { Remove-Item -LiteralPath $backup -Recurse -Force } catch { [Console]::Error.WriteLine('The incomplete backup folder could not be removed.') }
        }
        exit 10
    }
    exit 13
}
