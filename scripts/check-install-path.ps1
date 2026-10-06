param(
    [Parameter(Mandatory=$true)][string]$InstallDirectory,
    [Parameter(Mandatory=$true)][string]$DirectoryListPath,
    [Parameter(Mandatory=$false)][string]$FileListPath
)
$ErrorActionPreference = 'Stop'
try {
    if ([string]::IsNullOrWhiteSpace($FileListPath)) { $FileListPath = Join-Path $PSScriptRoot 'BeamKeep-install-file-list.json' }
    if ([string]::IsNullOrWhiteSpace($InstallDirectory) -or ![IO.Path]::IsPathRooted($InstallDirectory)) { exit 10 }
    $installRoot = [IO.Path]::GetFullPath($InstallDirectory).TrimEnd([char]92)
    if ($installRoot.Length -lt 4 -or $installRoot -notmatch '^[A-Za-z]:\\') { exit 10 }

    function Test-RegularDirectory([string]$Path) {
        if (!(Test-Path -LiteralPath $Path)) { return $true }
        $attributes = [IO.File]::GetAttributes($Path)
        return (($attributes -band [IO.FileAttributes]::Directory) -ne 0) -and (($attributes -band [IO.FileAttributes]::ReparsePoint) -eq 0)
    }

    $volumeRoot = [IO.Path]::GetPathRoot($installRoot)
    $current = $volumeRoot.TrimEnd([char]92)
    if (!(Test-RegularDirectory $volumeRoot)) { exit 10 }
    $tail = $installRoot.Substring($volumeRoot.Length)
    foreach ($segment in ($tail -split '[\\/]')) {
        if ([string]::IsNullOrWhiteSpace($segment) -or $segment -eq '.' -or $segment -eq '..') { exit 10 }
        $current = [IO.Path]::Combine($current, $segment)
        if (!(Test-RegularDirectory $current)) { exit 10 }
    }

    $directoryEntries = @(Get-Content -LiteralPath $DirectoryListPath)
    if ($directoryEntries.Count -eq 0) { exit 10 }
    foreach ($relative in $directoryEntries) {
        if ([string]::IsNullOrWhiteSpace($relative) -or [IO.Path]::IsPathRooted($relative) -or $relative.Contains(':')) { exit 10 }
        $parts = $relative -split '[\\/]'
        if (@($parts | Where-Object { $_ -eq '' -or $_ -eq '.' -or $_ -eq '..' }).Count -gt 0) { exit 10 }
        $directory = $installRoot
        foreach ($part in $parts) {
            $directory = [IO.Path]::Combine($directory, $part)
            if (!(Test-RegularDirectory $directory)) { exit 10 }
        }
    }

    $json = [IO.File]::ReadAllText($FileListPath)
    $parsed = ConvertFrom-Json -InputObject $json
    $fileEntries = @($parsed)
    if ($fileEntries.Count -eq 1 -and $fileEntries[0].file -is [array]) {
        $fileEntries = @($fileEntries[0].file | ForEach-Object { [pscustomobject]@{ file = $_ } })
    }
    if ($fileEntries.Count -eq 0) { exit 10 }
    function Get-PackageLeafPath([string]$Relative) {
        if ([string]::IsNullOrWhiteSpace($Relative) -or [IO.Path]::IsPathRooted($Relative) -or $Relative.Contains(':')) { throw 'Invalid package leaf path.' }
        $parts = $Relative -split '[\\/]'
        if (@($parts | Where-Object { $_ -eq '' -or $_ -eq '.' -or $_ -eq '..' }).Count -gt 0) { throw 'Invalid package leaf path.' }
        $path = $installRoot
        foreach ($part in $parts) { $path = [IO.Path]::Combine($path, $part) }
        $full = [IO.Path]::GetFullPath($path)
        if (!$full.StartsWith($installRoot + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Package leaf escaped the install root.' }
        return $full
    }
    foreach ($entry in $fileEntries) {
        if ($null -eq $entry -or $entry.file -isnot [string] -or @($entry.PSObject.Properties).Count -ne 1 -or [string]::IsNullOrWhiteSpace([string]$entry.file)) { exit 10 }
        $leaf = Get-PackageLeafPath ([string]$entry.file)
        $existing = Get-Item -LiteralPath $leaf -Force -ErrorAction SilentlyContinue
        if ($null -ne $existing) {
            $attributes = $existing.Attributes
            if (($attributes -band [IO.FileAttributes]::Directory) -ne 0 -or ($attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { exit 10 }
        }
    }
    foreach ($relative in @('write-native-host-manifest.ps1', 'com.beamkeep.host.json', 'Uninstall.exe')) {
        $leaf = Get-PackageLeafPath $relative
        $existing = Get-Item -LiteralPath $leaf -Force -ErrorAction SilentlyContinue
        if ($null -ne $existing) {
            $attributes = $existing.Attributes
            if (($attributes -band [IO.FileAttributes]::Directory) -ne 0 -or ($attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { exit 10 }
        }
    }
    exit 0
} catch {
    exit 10
}
