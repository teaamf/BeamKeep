param(
    [Parameter(Mandatory=$true)][string]$InstallDirectory,
    [Parameter(Mandatory=$true)][string]$FileListPath
)
$ErrorActionPreference = 'Stop'
try {
    $active = @(Get-Process -Name 'BeamKeep.App','BeamKeep.Host' -ErrorAction SilentlyContinue)
    if ($active.Count -gt 0) { exit 11 }

    $installRoot = [IO.Path]::GetFullPath($InstallDirectory).TrimEnd([char]92)
    if ($installRoot.Length -lt 4 -or $installRoot -notmatch '^[A-Za-z]:\\') { exit 13 }
    $root = $installRoot + [IO.Path]::DirectorySeparatorChar
    # Windows PowerShell 5.1 can emit a top-level JSON array from the pipeline
    # as one object whose `file` property contains all values. Pass the JSON as
    # one InputObject and normalize both shapes before validating paths.
    $json = [IO.File]::ReadAllText($FileListPath)
    $parsed = ConvertFrom-Json -InputObject $json
    $entries = @($parsed)
    if ($entries.Count -eq 1 -and $entries[0].file -is [array]) {
        $entries = @($entries[0].file | ForEach-Object { [pscustomobject]@{ file = $_ } })
    }
    if ($entries.Count -eq 0) { exit 13 }

    $paths = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    $directories = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    [void]$directories.Add($installRoot)
    foreach ($entry in $entries) {
        if (!$entry -or $entry.file -isnot [string] -or @($entry.PSObject.Properties).Count -ne 1) { exit 13 }
        $relative = [string]$entry.file
        if ([string]::IsNullOrWhiteSpace($relative) -or [IO.Path]::IsPathRooted($relative) -or $relative.Contains(':')) { exit 13 }
        $segments = $relative -split '[\\/]'
        if (@($segments | Where-Object { $_ -eq '' -or $_ -eq '.' -or $_ -eq '..' }).Count -gt 0) { exit 13 }
        $full = [IO.Path]::GetFullPath((Join-Path $root $relative))
        if (!$full.StartsWith($root, [StringComparison]::OrdinalIgnoreCase)) { exit 13 }
        [void]$paths.Add($full)
        $directory = $installRoot
        for ($index = 0; $index -lt $segments.Count - 1; $index++) {
            $directory = [IO.Path]::GetFullPath([IO.Path]::Combine($directory, $segments[$index]))
            if (!$directory.StartsWith($root, [StringComparison]::OrdinalIgnoreCase)) { exit 13 }
            [void]$directories.Add($directory)
        }
    }
    foreach ($extra in @('com.beamkeep.host.json','write-native-host-manifest.ps1','Uninstall.exe')) {
        [void]$paths.Add([IO.Path]::GetFullPath((Join-Path $root $extra)))
    }

    $volumeRoot = [IO.Path]::GetPathRoot($installRoot)
    if (Test-Path -LiteralPath $volumeRoot) {
        $rootAttributes = [IO.File]::GetAttributes($volumeRoot)
        if (($rootAttributes -band [IO.FileAttributes]::Directory) -eq 0 -or ($rootAttributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { exit 13 }
    }
    $current = $volumeRoot
    foreach ($segment in ($installRoot.Substring($volumeRoot.Length) -split '[\\/]')) {
        if ([string]::IsNullOrWhiteSpace($segment) -or $segment -eq '.' -or $segment -eq '..') { exit 13 }
        $current = [IO.Path]::Combine($current, $segment)
        if (Test-Path -LiteralPath $current) {
            $attributes = [IO.File]::GetAttributes($current)
            if (($attributes -band [IO.FileAttributes]::Directory) -eq 0 -or ($attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { exit 13 }
        }
    }
    foreach ($directory in $directories) {
        if (!(Test-Path -LiteralPath $directory)) { continue }
        $attributes = [IO.File]::GetAttributes($directory)
        if (($attributes -band [IO.FileAttributes]::Directory) -eq 0 -or ($attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { exit 13 }
    }

    foreach ($path in $paths) {
        if (!(Test-Path -LiteralPath $path -PathType Leaf)) {
            if (Test-Path -LiteralPath $path) { exit 13 }
            continue
        }
        $attributes = [IO.File]::GetAttributes($path)
        if (($attributes -band [IO.FileAttributes]::Directory) -ne 0 -or ($attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { exit 13 }
        $opened = $false
        for ($attempt = 0; $attempt -lt 3; $attempt++) {
            $stream = $null
            try {
                $stream = [IO.File]::Open($path, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::None)
                $opened = $true
                break
            } catch {
                if ($attempt -lt 2) { Start-Sleep -Milliseconds 250 }
            } finally {
                if ($stream) { $stream.Dispose() }
            }
        }
        if (!$opened) { exit 12 }
    }
    exit 0
} catch {
    exit 13
}
