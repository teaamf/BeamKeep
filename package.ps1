#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:DOTNET_CLI_HOME = Join-Path $PSScriptRoot '.cache\dotnet'
$env:NUGET_PACKAGES = Join-Path $PSScriptRoot '.cache\nuget'
$dotnetExe = Join-Path $PSScriptRoot '.tools\dotnet\dotnet.exe'
$packageRoot = Join-Path $PSScriptRoot 'artifacts\package'
$output = Join-Path $packageRoot '.BeamKeep.staging'
$releaseRoot = Join-Path $PSScriptRoot 'artifacts\release'
$releaseStage = Join-Path $releaseRoot '.BeamKeep-Setup.staging.exe'
New-Item -ItemType Directory -Path $packageRoot -Force | Out-Null
New-Item -ItemType Directory -Path $releaseRoot -Force | Out-Null
foreach ($target in @($output, $releaseStage)) {
    if (Test-Path -LiteralPath $target) {
        $resolved = [IO.Path]::GetFullPath($target)
        if (!$resolved.StartsWith([IO.Path]::GetFullPath($PSScriptRoot) + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Staging path escaped the workspace.' }
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
New-Item -ItemType Directory -Path $output -Force | Out-Null
foreach ($project in @('src\BeamKeep.Host\BeamKeep.Host.csproj','src\BeamKeep.App\BeamKeep.App.csproj')) {
    & $dotnetExe restore $project -r win-x64 -p:SelfContained=true --locked-mode --nologo
    if ($LASTEXITCODE -ne 0) { throw "Locked package restore failed: $project" }
    & $dotnetExe publish $project -c Release -r win-x64 --self-contained true --no-restore -o $output --nologo
    if ($LASTEXITCODE -ne 0) { throw "Publish failed: $project" }
}
$nodeVersion = (& node --version).Trim()
if ($nodeVersion -ne 'v24.16.0') { throw "Packaging requires Node.js v24.16.0; found $nodeVersion." }
Push-Location (Join-Path $PSScriptRoot 'extension')
try {
    & npm.cmd ci
    if ($LASTEXITCODE -ne 0) { throw 'Locked extension dependency installation failed.' }
    & npm.cmd run build
    if ($LASTEXITCODE -ne 0) { throw 'Extension build failed.' }
} finally { Pop-Location }
$extensionOutput = Join-Path $output 'Extension'
New-Item -ItemType Directory -Path $extensionOutput -Force | Out-Null
Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'extension\dist') -Force | Copy-Item -Destination $extensionOutput -Recurse -Force
$extensionId = (Get-Content (Join-Path $PSScriptRoot 'extension\DEV_EXTENSION_ID.txt') -Raw).Trim()
if ($extensionId -notmatch '^[a-p]{32}$') { throw 'Invalid extension identity.' }
ConvertTo-Json -InputObject @("chrome-extension://$extensionId/") | Set-Content (Join-Path $output 'allowed-origins.json') -Encoding utf8NoBOM
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'README.md') -Destination $output

$noticeDirectory = Join-Path $output 'Licenses'
New-Item -ItemType Directory -Path $noticeDirectory -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'docs\THIRD_PARTY_NOTICES.md') -Destination $noticeDirectory
$appRuntime = Get-Content -LiteralPath (Join-Path $output 'BeamKeep.App.runtimeconfig.json') -Raw | ConvertFrom-Json
$runtimeNotices = @{
    'Microsoft.NETCore.App' = @('LICENSE.TXT', 'THIRD-PARTY-NOTICES.TXT')
    'Microsoft.WindowsDesktop.App' = @('LICENSE')
}
foreach ($framework in $runtimeNotices.Keys) {
    $runtimeVersion = ($appRuntime.runtimeOptions.includedFrameworks | Where-Object name -CEQ $framework).version
    if ($runtimeVersion -isnot [string] -or $runtimeVersion -cnotmatch '^\d+\.\d+\.\d+$') {
        throw "Cannot identify the shipped runtime pack for $framework."
    }
    $runtimePack = Join-Path $env:NUGET_PACKAGES "$($framework.ToLowerInvariant()).runtime.win-x64\$runtimeVersion"
    foreach ($notice in $runtimeNotices[$framework]) {
        Copy-Item -LiteralPath (Join-Path $runtimePack $notice) -Destination (Join-Path $noticeDirectory "$framework-$notice")
    }
}

& (Join-Path $PSScriptRoot 'scripts\get-nsis.ps1')
$nsisTools = Join-Path $PSScriptRoot '.tools\nsis\packages\nsis-tool\3.12.0\tools'
Copy-Item -LiteralPath (Join-Path $nsisTools 'COPYING') -Destination (Join-Path $noticeDirectory 'NSIS-COPYING.txt')
$validationManifest = Join-Path $output 'com.beamkeep.host.json'
$null = & (Join-Path $PSScriptRoot 'scripts\write-native-host-manifest.ps1') -InstallDirectory $output -ExtensionId $extensionId -ManifestPath $validationManifest
Remove-Item -LiteralPath $validationManifest -Force
$files = @(Get-ChildItem -LiteralPath $output -File -Recurse | Sort-Object FullName)
$manifest = @($files | Get-FileHash -Algorithm SHA256 | ForEach-Object { [ordered]@{file=[IO.Path]::GetRelativePath($output, $_.Path); Hash=$_.Hash.ToLowerInvariant()} })
ConvertTo-Json -InputObject $manifest -Depth 4 | Set-Content (Join-Path $output 'SHA256SUMS.json') -Encoding utf8NoBOM
& (Join-Path $PSScriptRoot 'scripts\verify-package.ps1') -PackageDirectory $output
$uninstallInclude = Join-Path $PSScriptRoot '.cache\BeamKeep-uninstall-files.nsh'
$packageFiles = @(Get-ChildItem -LiteralPath $output -File -Recurse | Sort-Object FullName)
$uninstallFileList = Join-Path $PSScriptRoot '.cache\BeamKeep-uninstall-file-list.json'
$installDirectoryList = Join-Path $PSScriptRoot '.cache\BeamKeep-install-directory-list.txt'
$uninstallEntries = @($packageFiles | ForEach-Object {
    $relative = [IO.Path]::GetRelativePath($output, $_.FullName)
    if ($relative -match '[$"]') { throw "Package path cannot be safely represented in NSIS: $relative" }
    [ordered]@{ file = $relative }
})
ConvertTo-Json -InputObject $uninstallEntries -Depth 4 | Set-Content -LiteralPath $uninstallFileList -Encoding utf8NoBOM
$packageDirectories = @(Get-ChildItem -LiteralPath $output -Directory -Recurse | Sort-Object FullName)
$installDirectories = @($packageDirectories | ForEach-Object {
    $relative = [IO.Path]::GetRelativePath($output, $_.FullName)
    if ($relative -match '[$":]') { throw "Package directory cannot be safely represented in the install preflight: $relative" }
    $relative
})
if ($installDirectories.Count -eq 0) { throw 'Package contains no directories for install-path validation.' }
[IO.File]::WriteAllText($installDirectoryList, [string]::Join([Environment]::NewLine, $installDirectories) + [Environment]::NewLine, [Text.UTF8Encoding]::new($false))
$uninstallLines = @('; Generated from the verified package file inventory. Do not edit.', '!macro BeamKeepCheckInitialFileCollisions')
foreach ($file in $packageFiles) {
    $relative = [IO.Path]::GetRelativePath($output, $file.FullName)
    if ($relative -match '[$"]') { throw "Package path cannot be safely represented in NSIS: $relative" }
    $uninstallLines += '  IfFileExists "$INSTDIR\' + $relative + '" 0 +2'
    $uninstallLines += '  Goto install_file_conflict'
}
foreach ($relative in @('write-native-host-manifest.ps1', 'com.beamkeep.host.json', 'Uninstall.exe')) {
    $uninstallLines += '  IfFileExists "$INSTDIR\' + $relative + '" 0 +2'
    $uninstallLines += '  Goto install_file_conflict'
}
$uninstallLines += '!macroend'
$uninstallLines += '!macro BeamKeepCheckInitialDirectoryCollisions'
foreach ($relative in $installDirectories) {
    $uninstallLines += '  IfFileExists "$INSTDIR\' + $relative + '" 0 +2'
    $uninstallLines += '  Goto install_file_conflict'
}
$uninstallLines += '!macroend'
$uninstallLines += '!macro BeamKeepCheckInitialRollbackFiles'
foreach ($file in $packageFiles) {
    $relative = [IO.Path]::GetRelativePath($output, $file.FullName)
    $uninstallLines += '  IfFileExists "$INSTDIR\' + $relative + '" initial_rollback_files_remain'
}
foreach ($relative in @('write-native-host-manifest.ps1', 'com.beamkeep.host.json')) {
    $uninstallLines += '  IfFileExists "$INSTDIR\' + $relative + '" initial_rollback_files_remain'
}
$uninstallLines += '!macroend'
$uninstallLines += '!macro BeamKeepDeleteInstalledFiles'
foreach ($file in $packageFiles) {
    $relative = [IO.Path]::GetRelativePath($output, $file.FullName)
    $uninstallLines += '  Delete "$INSTDIR\' + $relative + '"'
}
$uninstallLines += '!macroend'
$uninstallLines += '!macro BeamKeepCheckUninstalledFiles'
foreach ($file in $packageFiles) {
    $relative = [IO.Path]::GetRelativePath($output, $file.FullName)
    $uninstallLines += '  IfFileExists "$INSTDIR\' + $relative + '" uninstall_files_remain'
}
$uninstallLines += '!macroend'
$uninstallLines += '!macro BeamKeepCheckGeneratedFiles'
foreach ($relative in @('com.beamkeep.host.json', 'write-native-host-manifest.ps1')) {
    $uninstallLines += '  IfFileExists "$INSTDIR\' + $relative + '" uninstall_files_remain'
}
$uninstallLines += '!macroend'
$uninstallLines += '!macro BeamKeepRemoveInstalledDirectories'
foreach ($directory in @(Get-ChildItem -LiteralPath $output -Directory -Recurse | Sort-Object @{Expression={ $_.FullName.Substring($output.Length).Split([char]92).Count }; Descending=$true}, @{Expression={ $_.FullName }; Descending=$true})) {
    $relative = [IO.Path]::GetRelativePath($output, $directory.FullName)
    if ($relative -match '[$"]') { throw "Package path cannot be safely represented in NSIS: $relative" }
    $uninstallLines += '  RMDir "$INSTDIR\' + $relative + '"'
}
$uninstallLines += '!macroend'
[IO.File]::WriteAllText($uninstallInclude, [string]::Join([Environment]::NewLine, $uninstallLines) + [Environment]::NewLine, [Text.UTF8Encoding]::new($false))
$compiler = Join-Path $nsisTools 'Bin\makensis.exe'
& $compiler "/DPRODUCT_PACKAGE=$output" "/DSOURCE_ROOT=$PSScriptRoot" "/DOUTPUT_FILE=$releaseStage" "/DUNINSTALL_FILES=$uninstallInclude" "/DUNINSTALL_FILE_LIST=$uninstallFileList" "/DINSTALL_DIRECTORY_LIST=$installDirectoryList" (Join-Path $PSScriptRoot 'installer\BeamKeep.nsi')
if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $releaseStage)) { throw 'Installer compilation failed.' }

$promotionScript = Join-Path $PSScriptRoot 'scripts\promote-release.ps1'
& $promotionScript -WorkspaceRoot $PSScriptRoot -PackageRoot $packageRoot -ReleaseRoot $releaseRoot -VerifierScript (Join-Path $PSScriptRoot 'scripts\verify-package.ps1')
Write-Output 'Unsigned BeamKeep alpha installer created at artifacts\release\BeamKeep-Setup.exe. It is not a public production release.'

