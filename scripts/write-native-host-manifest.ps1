param(
    [Parameter(Mandatory)][string]$InstallDirectory,
    [Parameter(Mandatory)][ValidatePattern('^[a-p]{32}$')][string]$ExtensionId,
    [Parameter(Mandatory)][string]$ManifestPath
)
$ErrorActionPreference = 'Stop'
$install = [IO.Path]::GetFullPath($InstallDirectory)
$prefix = $install.TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
$hostExecutable = [IO.Path]::GetFullPath((Join-Path $install 'BeamKeep.Host.exe'))
$manifest = [IO.Path]::GetFullPath($ManifestPath)
if (!$hostExecutable.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase) -or !$manifest.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Native host paths must remain inside the selected installation directory.' }
if (!(Test-Path -LiteralPath $hostExecutable -PathType Leaf)) { throw 'Packaged host executable is missing.' }
$originsPath = Join-Path $install 'allowed-origins.json'
$origins = @(Get-Content -LiteralPath $originsPath -Raw | ConvertFrom-Json)
$expectedOrigin = "chrome-extension://$ExtensionId/"
if ($origins.Count -ne 1 -or $origins[0] -cne $expectedOrigin) { throw 'Packaged browser origin does not match the installer identity.' }
$content = [ordered]@{
    name = 'com.beamkeep.host'
    description = 'BeamKeep browser capture host'
    path = $hostExecutable
    type = 'stdio'
    allowed_origins = @($expectedOrigin)
}
$json = ConvertTo-Json -InputObject $content -Depth 4
[IO.File]::WriteAllText($manifest, $json, [Text.UTF8Encoding]::new($false))
$written = Get-Content -LiteralPath $manifest -Raw | ConvertFrom-Json
if ($written.name -cne 'com.beamkeep.host' -or $written.path -cne $hostExecutable -or $written.type -cne 'stdio' -or @($written.allowed_origins).Count -ne 1 -or $written.allowed_origins[0] -cne $expectedOrigin) { throw 'Native host manifest read-back did not match the requested configuration.' }
Write-Output 'Native host manifest created and checked.'
