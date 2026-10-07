#Requires -Version 7.0
# Writes a CycloneDX 1.5 SBOM for the built package and installer. It reads only files on
# disk: the package checksum manifest, the shipped runtimeconfig files and the extension
# lockfile. It establishes inventory, not license or vulnerability review; those remain
# human-reviewed release evidence (RELEASE_GATES.md, sbom-and-dependencies).
param(
    [string]$PackageDirectory = (Join-Path (Split-Path $PSScriptRoot) 'artifacts\package\BeamKeep'),
    [string]$InstallerPath = (Join-Path (Split-Path $PSScriptRoot) 'artifacts\release\BeamKeep-Setup.exe'),
    [string]$OutputPath = (Join-Path (Split-Path $PSScriptRoot) 'artifacts\production\sbom.cdx.json')
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
& (Join-Path $PSScriptRoot 'verify-package.ps1') -PackageDirectory $PackageDirectory | Out-Null
if (!(Test-Path -LiteralPath $InstallerPath)) { throw 'Installer missing; run package.ps1 first.' }
$version = ([xml](Get-Content -LiteralPath (Join-Path $root 'Directory.Build.props') -Raw)).Project.PropertyGroup.Version
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Product version missing from Directory.Build.props.' }

# Shipped .NET frameworks come from the published runtimeconfig files, never from the SDK.
$frameworks = @{}
foreach ($config in Get-ChildItem -LiteralPath $PackageDirectory -Filter '*.runtimeconfig.json') {
    foreach ($framework in (Get-Content -LiteralPath $config.FullName -Raw | ConvertFrom-Json).runtimeOptions.includedFrameworks) {
        if ($framework.name -notin @('Microsoft.NETCore.App', 'Microsoft.WindowsDesktop.App')) { throw "Unreviewed framework: $($framework.name)" }
        $frameworks[$framework.name] = $framework.version
    }
}
if ($frameworks.Count -ne 2) { throw 'Expected the .NET and Windows Desktop runtimes in the package.' }

$components = [Collections.Generic.List[object]]::new()
foreach ($name in $frameworks.Keys | Sort-Object) {
    $pack = "$name.Runtime.win-x64"
    $components.Add([ordered]@{
        type = 'framework'; 'bom-ref' = "pkg:nuget/$pack@$($frameworks[$name])"; name = $pack; version = $frameworks[$name]
        purl = "pkg:nuget/$pack@$($frameworks[$name])"; scope = 'required'; licenses = @(@{ license = @{ id = 'MIT' } })
        externalReferences = @(@{ type = 'website'; url = 'https://github.com/dotnet/runtime' })
    })
}
$components.Add([ordered]@{
    type = 'application'; 'bom-ref' = 'nsis-installer-stub'; name = 'NSIS installer stub'; version = '3.12'; scope = 'required'
    description = 'Installer runtime embedded in BeamKeep-Setup.exe. NSIS is mainly zlib/libpng; its distribution also has bzip2 and CPL parts, so license review must confirm which apply to the stub and compressor used.'
    licenses = @(@{ license = @{ id = 'Zlib' } })
    externalReferences = @(@{ type = 'website'; url = 'https://nsis.sourceforge.io/License' })
})
# The extension bundle imports no npm code; these packages only build it.
$lock = Get-Content -LiteralPath (Join-Path $root 'extension\package-lock.json') -Raw | ConvertFrom-Json -AsHashtable
foreach ($dependency in $lock.packages['']['devDependencies'].Keys | Sort-Object) {
    $entry = $lock.packages["node_modules/$dependency"]
    if ($null -eq $entry) { throw "Lockfile missing $dependency" }
    $component = [ordered]@{
        type = 'library'; 'bom-ref' = "pkg:npm/$dependency@$($entry.version)"; name = $dependency; version = $entry.version
        purl = "pkg:npm/$($dependency -replace '^@', '%40')@$($entry.version)"; scope = 'excluded'
        description = 'Build-time only; not shipped in the extension bundle.'
    }
    if ($entry.license) { $component.licenses = @(@{ license = @{ id = $entry.license } }) }
    if ($entry.integrity) { $component.hashes = @(@{ alg = 'SHA-512'; content = [Convert]::ToHexString([Convert]::FromBase64String(($entry.integrity -split '-', 2)[1])).ToLowerInvariant() }) }
    $components.Add($component)
}
foreach ($entry in @(Get-Content -LiteralPath (Join-Path $PackageDirectory 'SHA256SUMS.json') -Raw | ConvertFrom-Json) | Sort-Object file) {
    $components.Add([ordered]@{ type = 'file'; 'bom-ref' = "file:$($entry.file)"; name = ($entry.file -replace '\\', '/'); hashes = @(@{ alg = 'SHA-256'; content = $entry.Hash.ToLowerInvariant() }) })
}

$installerHash = (Get-FileHash -LiteralPath $InstallerPath -Algorithm SHA256).Hash.ToLowerInvariant()
$bom = [ordered]@{
    bomFormat = 'CycloneDX'; specVersion = '1.5'; serialNumber = "urn:uuid:$([Guid]::NewGuid())"; version = 1
    metadata = [ordered]@{
        timestamp = [DateTimeOffset]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ')
        tools = @(@{ name = 'scripts/write-sbom.ps1' })
        component = [ordered]@{ type = 'application'; 'bom-ref' = 'beamkeep'; name = 'BeamKeep'; version = $version
            hashes = @(@{ alg = 'SHA-256'; content = $installerHash }); description = 'Unsigned BeamKeep installer (BeamKeep-Setup.exe).' }
    }
    components = $components
    dependencies = @(@{ ref = 'beamkeep'; dependsOn = @($components | Where-Object { $_.scope -eq 'required' } | ForEach-Object { $_.'bom-ref' }) })
}
New-Item -ItemType Directory -Path (Split-Path $OutputPath) -Force | Out-Null
$bom | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $OutputPath -Encoding utf8NoBOM
$fileCount = @($components | Where-Object { $_.type -eq 'file' }).Count
Write-Output "SBOM: $($frameworks.Count) frameworks, 1 installer runtime, $(@($components | Where-Object { $_.scope -eq 'excluded' }).Count) build-only packages, $fileCount files. SHA-256 $((Get-FileHash -LiteralPath $OutputPath).Hash.ToLowerInvariant())"
Write-Output 'Inventory only: license and vulnerability review remain human release evidence.'
