$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$toolRoot = Join-Path $repo '.tools\nsis'
$restoreDir = Join-Path $toolRoot 'restore'
$packages = Join-Path $toolRoot 'packages'
$dotnet = Join-Path $repo '.tools\dotnet\dotnet.exe'
$packageDir = Join-Path $packages 'nsis-tool\3.12.0'
$nupkg = Join-Path $packageDir 'nsis-tool.3.12.0.nupkg'
$compiler = Join-Path $packageDir 'tools\Bin\makensis.exe'
$expectedSha512 = 'rwd6590uGbU1rXTMFgQiYafiOn3VIWn8gGehRXI92NkzItCmCdSVIvVqZhirHdtvzykw08GAjqZdlSQ+OsN8dA=='
if (!(Test-Path -LiteralPath $dotnet)) { throw 'Run bootstrap.ps1 before building the installer.' }
New-Item -ItemType Directory -Path $restoreDir -Force | Out-Null
$project = Join-Path $restoreDir 'BeamKeepInstallerToolFetcher.csproj'
if (!(Test-Path -LiteralPath $project)) {
    $content = '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><PackageId>BeamKeepInstallerToolFetcher</PackageId><IsPackable>false</IsPackable></PropertyGroup><ItemGroup><PackageReference Include="NSIS-Tool" Version="3.12.0" /></ItemGroup></Project>'
    [IO.File]::WriteAllText($project, $content, [Text.UTF8Encoding]::new($false))
}
$env:DOTNET_CLI_HOME = Join-Path $repo '.cache\dotnet'
$env:NUGET_PACKAGES = $packages
& $dotnet restore $project --source 'https://api.nuget.org/v3/index.json' --nologo
if ($LASTEXITCODE -ne 0) { throw 'Pinned NSIS-Tool restore failed.' }
if (!(Test-Path -LiteralPath $nupkg)) { throw 'The pinned NSIS-Tool package is missing.' }
$sha512 = [Security.Cryptography.SHA512]::Create()
try { $actualSha512 = [Convert]::ToBase64String($sha512.ComputeHash([IO.File]::ReadAllBytes($nupkg))) } finally { $sha512.Dispose() }
if ($actualSha512 -cne $expectedSha512) { throw 'NSIS-Tool NuGet SHA-512 verification failed.' }
& $dotnet nuget verify $nupkg --all
if ($LASTEXITCODE -ne 0) { throw 'NuGet repository signature verification failed for NSIS-Tool.' }
if (!(Test-Path -LiteralPath $compiler)) { throw 'NSIS-Tool package is missing makensis.' }
$version = (& $compiler /VERSION | Out-String).Trim()
if ($version -ne 'v3.12') { throw "Unexpected NSIS compiler version: $version" }
Write-Output "Verified NuGet-signed NSIS-Tool 3.12.0 (NSIS $version), SHA-512 pinned; installed only under .tools."