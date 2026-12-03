#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$repo = Split-Path $PSScriptRoot -Parent
$package = Join-Path $repo 'artifacts\package\BeamKeep'
$installer = Join-Path $repo 'artifacts\release\BeamKeep-Setup.exe'
& (Join-Path $PSScriptRoot 'verify-package.ps1') -PackageDirectory $package
if (!(Test-Path -LiteralPath $installer -PathType Leaf)) { throw 'Build BeamKeep-Setup.exe before running installer smoke.' }

function Get-KeyRecordForHive([Microsoft.Win32.RegistryHive]$Hive, [Microsoft.Win32.RegistryView]$View, [string]$Path) {
    $base = [Microsoft.Win32.RegistryKey]::OpenBaseKey($Hive, $View)
    try {
        $key = $base.OpenSubKey($Path)
        if (!$key) { return $null }
        try {
            $values = [ordered]@{}
            foreach ($name in ($key.GetValueNames() | Sort-Object)) {
                $value = $key.GetValue($name, $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
                if ($value -is [byte[]]) { $value = [Convert]::ToBase64String($value) }
                $values[$name] = [ordered]@{kind=[string]$key.GetValueKind($name); value=$value}
            }
            return ,$values
        } finally { $key.Dispose() }
    } finally { $base.Dispose() }
}
function Get-KeyRecord([Microsoft.Win32.RegistryView]$View, [string]$Path) {
    return Get-KeyRecordForHive ([Microsoft.Win32.RegistryHive]::CurrentUser) $View $Path
}
function Set-UserStringForView([string]$Path, [string]$Name, [string]$Value, [Microsoft.Win32.RegistryView]$View) {
    $base = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::CurrentUser, $View)
    try {
        $key = $base.CreateSubKey($Path)
        try { $key.SetValue($Name, $Value, [Microsoft.Win32.RegistryValueKind]::String) } finally { $key.Dispose() }
    } finally { $base.Dispose() }
}
function Set-UserString([string]$Path, [string]$Name, [string]$Value) {
    Set-UserStringForView $Path $Name $Value ([Microsoft.Win32.RegistryView]::Registry64)
}
function Remove-UserStringIfExactForView([string]$Path, [string]$Name, [string]$Expected, [Microsoft.Win32.RegistryView]$View) {
    $base = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::CurrentUser, $View)
    try {
        $key = $base.OpenSubKey($Path, $true)
        if (!$key) { return }
        try {
            $value = $key.GetValue($Name, $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
            if ($value -cne $Expected) { throw "Refusing to remove a changed test registry value: $Path" }
            $key.DeleteValue($Name, $false)
            $hasNoValues = $key.GetValueNames().Count -eq 0
            $hasNoChildren = $key.GetSubKeyNames().Count -eq 0
        } finally { $key.Dispose() }
        if ($hasNoValues -and $hasNoChildren) { $base.DeleteSubKey($Path, $false) }
    } finally { $base.Dispose() }
}
function Remove-UserStringIfExact([string]$Path, [string]$Name, [string]$Expected) {
    Remove-UserStringIfExactForView $Path $Name $Expected ([Microsoft.Win32.RegistryView]::Registry64)
}
function Get-UserSubkeyValue([string]$Path, [string]$Subkey, [string]$Name) {
    $base = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::CurrentUser, [Microsoft.Win32.RegistryView]::Registry64)
    try {
        $key = $base.OpenSubKey("$Path\$Subkey")
        if (!$key) { return $null }
        try { return $key.GetValue($Name, $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames) } finally { $key.Dispose() }
    } finally { $base.Dispose() }
}
function Get-HiveSnapshot {
    $snapshot = [ordered]@{}
    $paths = @(
        'Software\Google\Chrome\NativeMessagingHosts\com.beamkeep.host',
        'Software\Microsoft\Edge\NativeMessagingHosts\com.beamkeep.host',
        'Software\Chromium\NativeMessagingHosts\com.beamkeep.host',
        'Software\BeamKeep',
        'Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep'
    )
    foreach ($hive in @([Microsoft.Win32.RegistryHive]::CurrentUser, [Microsoft.Win32.RegistryHive]::LocalMachine)) {
        foreach ($view in @([Microsoft.Win32.RegistryView]::Registry64, [Microsoft.Win32.RegistryView]::Registry32)) {
            foreach ($path in $paths) {
                $snapshot["$($hive.ToString())|$($view.ToString())|$path"] = Get-KeyRecordForHive $hive $view $path
            }
        }
    }
    return (ConvertTo-Json -InputObject $snapshot -Depth 10 -Compress)
}
function Get-DataDigest {
    $data = Join-Path $env:LOCALAPPDATA 'BeamKeep'
    if (!(Test-Path -LiteralPath $data)) { return '<absent>' }
    $lines = @(Get-ChildItem -LiteralPath $data -File -Recurse | Sort-Object FullName | ForEach-Object {
        [IO.Path]::GetRelativePath($data, $_.FullName) + ':' + (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash
    })
    return [string]::Join([Environment]::NewLine, $lines)
}
function Invoke-SilentInstaller([string]$Exe, [string[]]$Arguments, [string]$Label, [int]$TimeoutMilliseconds = 120000) {
    $process = Start-Process -FilePath $Exe -ArgumentList $Arguments -WindowStyle Hidden -PassThru
    if (!$process.WaitForExit($TimeoutMilliseconds)) {
        Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
        throw "$Label timed out."
    }
    $process.Refresh()
    return $process.ExitCode
}
function Invoke-SilentUninstaller([string]$UninstallerPath, [string]$InstallDirectory, [string]$Label, [int]$TimeoutMilliseconds = 120000) {
    $resolvedInstall = [IO.Path]::GetFullPath($InstallDirectory)
    $installParent = [IO.Path]::GetFullPath((Split-Path $resolvedInstall -Parent))
    $copyPath = Join-Path $installParent ('BeamKeep-uninstaller-run-' + [Guid]::NewGuid().ToString('N') + '.exe')
    $resolvedCopy = [IO.Path]::GetFullPath($copyPath)
    if (!$installParent.StartsWith([IO.Path]::GetFullPath((Join-Path $repo 'artifacts')) + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Uninstaller smoke copy escaped artifacts.' }
    if ($resolvedCopy.StartsWith($resolvedInstall.TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Uninstaller smoke copy must live outside the install directory.' }
    if (Test-Path -LiteralPath $copyPath) { throw 'Generated uninstaller smoke copy already exists.' }
    Copy-Item -LiteralPath $UninstallerPath -Destination $copyPath
    try {
        return Invoke-SilentInstaller $copyPath @('/S', "_?=$resolvedInstall") $Label $TimeoutMilliseconds
    } finally {
        if (Test-Path -LiteralPath $copyPath -PathType Leaf) { Remove-Item -LiteralPath $copyPath -Force }
    }
}
function Remove-TestJunction([string]$Path) {
    if (!(Test-Path -LiteralPath $Path)) { return }
    $item = Get-Item -LiteralPath $Path -Force
    if (($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -eq 0) { throw "Refusing to remove a non-junction test path: $Path" }
    & $env:ComSpec /d /c "rmdir `"$Path`""
    if ($LASTEXITCODE -ne 0 -or (Test-Path -LiteralPath $Path)) { throw "Could not remove test junction: $Path" }
}

$startMenu = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\BeamKeep'
$oldInstall = Get-KeyRecord ([Microsoft.Win32.RegistryView]::Registry64) 'Software\BeamKeep'
$uninstallKey = Get-KeyRecord ([Microsoft.Win32.RegistryView]::Registry64) 'Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep'
if ($oldInstall -or $uninstallKey) { throw 'BLOCKED: a BeamKeep install/ARP key already exists. Run smoke in an isolated user profile; no existing installation was changed.' }
if (Test-Path -LiteralPath $startMenu) { throw 'BLOCKED: a BeamKeep Start-menu folder already exists. Run smoke in an isolated user profile; it was left untouched.' }

$registryPaths = @(
    'Software\Google\Chrome\NativeMessagingHosts\com.beamkeep.host',
    'Software\Microsoft\Edge\NativeMessagingHosts\com.beamkeep.host',
    'Software\Chromium\NativeMessagingHosts\com.beamkeep.host'
)
foreach ($hive in @([Microsoft.Win32.RegistryHive]::CurrentUser, [Microsoft.Win32.RegistryHive]::LocalMachine)) {
    foreach ($view in @([Microsoft.Win32.RegistryView]::Registry32, [Microsoft.Win32.RegistryView]::Registry64)) {
        foreach ($path in $registryPaths) {
            $record = Get-KeyRecordForHive $hive $view $path
            if ($record -and $record.Count -gt 0) { throw "BLOCKED: pre-existing native host registration at $hive\$view\$path. Preserve it and run smoke in a clean registration environment." }
        }
    }
}

$priorHive = Get-HiveSnapshot
$priorData = Get-DataDigest
$testRoot = Join-Path $repo ('artifacts\install-smoke\BeamKeep-' + [Guid]::NewGuid().ToString('N'))
$parent = Split-Path $testRoot -Parent
New-Item -ItemType Directory -Path $parent -Force | Out-Null
$resolvedParent = [IO.Path]::GetFullPath($parent)
if (!$resolvedParent.StartsWith([IO.Path]::GetFullPath((Join-Path $repo 'artifacts')) + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Smoke-test install path escaped artifacts.' }
if (Test-Path -LiteralPath $testRoot) { throw 'Generated smoke-test target already exists.' }
$sentinel = Join-Path $testRoot 'BeamKeep-smoke-user-file.txt'
$appProcess = $null
$lockedStream = $null
$ownedRegistry32Fixture = @()

New-Item -ItemType Directory -Path $testRoot | Out-Null
$collisionFile = Join-Path $testRoot 'BeamKeep.App.exe'
$collisionText = 'Keep this pre-existing file unchanged.'
[IO.File]::WriteAllText($collisionFile, $collisionText, [Text.UTF8Encoding]::new($false))
try {
    $code = Invoke-SilentInstaller $installer @('/S', "/D=$testRoot") 'File-collision setup'
    if ($code -ne 10) { throw "Expected silent file-collision refusal exit code 10, got $code." }
    if ([IO.File]::ReadAllText($collisionFile) -cne $collisionText) { throw 'Setup changed a pre-existing colliding file.' }
    $files = @(Get-ChildItem -LiteralPath $testRoot -Force)
    if ($files.Count -ne 1 -or $files[0].FullName -cne $collisionFile) { throw 'File-collision setup wrote package files before refusing.' }
    if ((Get-HiveSnapshot) -cne $priorHive) { throw 'File-collision setup changed registry state.' }
    Write-Output 'PASS setup refuses a colliding install file without changing it or writing registry state'
} finally {
    if ((Test-Path -LiteralPath $collisionFile -PathType Leaf) -and [IO.File]::ReadAllText($collisionFile) -ceq $collisionText) { Remove-Item -LiteralPath $collisionFile -Force }
    if ((Test-Path -LiteralPath $testRoot) -and @(Get-ChildItem -LiteralPath $testRoot -Force).Count -eq 0) { Remove-Item -LiteralPath $testRoot -Force }
}

New-Item -ItemType Directory -Path $testRoot | Out-Null
$emptyPackageDirectory = Join-Path $testRoot 'Extension'
New-Item -ItemType Directory -Path $emptyPackageDirectory | Out-Null
try {
    $stateBefore = Get-HiveSnapshot
    $code = Invoke-SilentInstaller $installer @('/S', "/D=$testRoot") 'Empty package-directory collision setup'
    if ($code -ne 10) { throw "Expected empty package-directory collision exit code 10, got $code." }
    if (!(Test-Path -LiteralPath $emptyPackageDirectory -PathType Container) -or @(Get-ChildItem -LiteralPath $emptyPackageDirectory -Force).Count -ne 0) { throw 'Setup altered a pre-existing empty package directory.' }
    if ((Get-HiveSnapshot) -cne $stateBefore) { throw 'Empty package-directory collision changed registry state.' }
    if (@(Get-ChildItem -LiteralPath $testRoot -Force).Count -ne 1) { throw 'Setup wrote files beside a pre-existing empty package directory.' }
    Write-Output 'PASS setup refuses and preserves a pre-existing empty package directory'
} finally {
    if (Test-Path -LiteralPath $emptyPackageDirectory) {
        if (@(Get-ChildItem -LiteralPath $emptyPackageDirectory -Force).Count -eq 0) { Remove-Item -LiteralPath $emptyPackageDirectory -Force }
    }
    if ((Test-Path -LiteralPath $testRoot) -and @(Get-ChildItem -LiteralPath $testRoot -Force).Count -eq 0) { Remove-Item -LiteralPath $testRoot -Force }
}

New-Item -ItemType Directory -Path $startMenu -Force | Out-Null
try {
    $stateBefore = Get-HiveSnapshot
    $code = Invoke-SilentInstaller $installer @('/S', "/D=$testRoot") 'Empty Start-menu collision setup'
    if ($code -ne 10) { throw "Expected empty Start-menu collision exit code 10, got $code." }
    if (!(Test-Path -LiteralPath $startMenu -PathType Container) -or @(Get-ChildItem -LiteralPath $startMenu -Force).Count -ne 0) { throw 'Setup altered a pre-existing empty Start-menu folder.' }
    if ((Get-HiveSnapshot) -cne $stateBefore -or (Test-Path -LiteralPath $testRoot)) { throw 'Empty Start-menu collision changed registry state or created the install folder.' }
    Write-Output 'PASS setup refuses and preserves a pre-existing empty Start-menu folder'
} finally {
    if ((Test-Path -LiteralPath $startMenu) -and @(Get-ChildItem -LiteralPath $startMenu -Force).Count -eq 0) { Remove-Item -LiteralPath $startMenu -Force }
}

$junctionTestRoot = $testRoot
$junctionPath = Join-Path $junctionTestRoot 'Extension'
$junctionTarget = Join-Path (Split-Path $junctionTestRoot -Parent) ('external-setup-' + [Guid]::NewGuid().ToString('N'))
$junctionSentinel = Join-Path $junctionTarget 'manifest.json'
$junctionText = 'External target must remain unchanged.'
New-Item -ItemType Directory -Path $junctionTestRoot, $junctionTarget -Force | Out-Null
[IO.File]::WriteAllText($junctionSentinel, $junctionText, [Text.UTF8Encoding]::new($false))
New-Item -ItemType Junction -Path $junctionPath -Target $junctionTarget | Out-Null
try {
    $stateBefore = Get-HiveSnapshot
    $code = Invoke-SilentInstaller $installer @('/S', "/D=$junctionTestRoot") 'Junction install-path setup'
    if ($code -ne 10) { throw "Expected reparse-path setup refusal exit code 10, got $code." }
    if ([IO.File]::ReadAllText($junctionSentinel) -cne $junctionText -or (Get-HiveSnapshot) -cne $stateBefore) { throw 'Junction setup altered the external target or registration state.' }
    if (@(Get-ChildItem -LiteralPath $junctionTestRoot -Force).Count -ne 1) { throw 'Junction setup wrote package files before refusing.' }
    Write-Output 'PASS setup refuses a junction inside the package path without touching its target'
} finally {
    Remove-TestJunction $junctionPath
    if ((Test-Path -LiteralPath $junctionSentinel -PathType Leaf) -and [IO.File]::ReadAllText($junctionSentinel) -ceq $junctionText) { Remove-Item -LiteralPath $junctionSentinel -Force }
    if ((Test-Path -LiteralPath $junctionTarget) -and @(Get-ChildItem -LiteralPath $junctionTarget -Force).Count -eq 0) { Remove-Item -LiteralPath $junctionTarget -Force }
    if ((Test-Path -LiteralPath $junctionTestRoot) -and @(Get-ChildItem -LiteralPath $junctionTestRoot -Force).Count -eq 0) { Remove-Item -LiteralPath $junctionTestRoot -Force }
}

function Test-SilentManifestFailure {
    $fixtureId = [Guid]::NewGuid().ToString('N')
    $sourceFixture = Join-Path $parent ('BeamKeep-failing-source-' + $fixtureId)
    $failureInstaller = Join-Path $parent ('BeamKeep-manifest-failure-' + $fixtureId + '.exe')
    $failureInstallRoot = Join-Path $parent ('BeamKeep-manifest-failure-install-' + $fixtureId)
    $upgradeInstallRoot = Join-Path $parent ('BeamKeep-manifest-upgrade-install-' + $fixtureId)
    $preexistingInstallRoot = Join-Path $parent ('BeamKeep-preexisting-root-' + $fixtureId)
    $failurePackage = Join-Path $parent ('BeamKeep-failure-package-' + $fixtureId)
    $writerMarker = Join-Path $parent ('BeamKeep-manifest-writer-ran-' + $fixtureId + '.txt')
    $scriptsFixture = Join-Path $sourceFixture 'scripts'
    $extensionFixture = Join-Path $failurePackage 'Extension'
    $failureInclude = Join-Path $sourceFixture 'uninstall-files.nsh'
    $failureFileList = Join-Path $sourceFixture 'file-list.json'
    $failureDirectoryList = Join-Path $sourceFixture 'directory-list.txt'
    $compiler = Join-Path $repo '.tools\nsis\packages\nsis-tool\3.12.0\tools\Bin\makensis.exe'
    if (!(Test-Path -LiteralPath $compiler -PathType Leaf)) { throw 'NSIS compiler is unavailable for manifest-failure regression test.' }
    $sources = [IO.Path]::GetFullPath($sourceFixture)
    if (!$sources.StartsWith([IO.Path]::GetFullPath((Join-Path $repo 'artifacts')) + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Manifest-failure fixture escaped artifacts.' }
    New-Item -ItemType Directory -Path $scriptsFixture -Force | Out-Null
    New-Item -ItemType Directory -Path $extensionFixture -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $repo 'scripts\check-install-path.ps1') -Destination $scriptsFixture
    Copy-Item -LiteralPath (Join-Path $repo 'scripts\check-uninstall-ready.ps1') -Destination $scriptsFixture
    Copy-Item -LiteralPath (Join-Path $repo 'scripts\manage-upgrade-backup.ps1') -Destination $scriptsFixture
    [IO.File]::WriteAllText((Join-Path $failurePackage 'payload.txt'), 'test payload', [Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText((Join-Path $failurePackage 'BeamKeep.App.exe'), 'incoming app replacement', [Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText((Join-Path $failurePackage 'upgrade-only.txt'), 'new upgrade-only file', [Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText((Join-Path $extensionFixture 'payload.txt'), 'extension payload', [Text.UTF8Encoding]::new($false))
    $writerScript = "param([string]`$InstallDirectory,[string]`$ExtensionId,[string]`$ManifestPath)`r`n[IO.File]::AppendAllText('$writerMarker','writer invoked;',[Text.UTF8Encoding]::new(`$false))`r`nexit 99`r`n"
    [IO.File]::WriteAllText((Join-Path $scriptsFixture 'write-native-host-manifest.ps1'), $writerScript, [Text.UTF8Encoding]::new($false))
    $macroLines = @(
        '; Small deterministic failure fixture.'
        '!macro BeamKeepCheckInitialFileCollisions'
        '  IfFileExists "$INSTDIR\payload.txt" 0 +2'
        '  Goto install_file_conflict'
        '  IfFileExists "$INSTDIR\BeamKeep.App.exe" 0 +2'
        '  Goto install_file_conflict'
        '  IfFileExists "$INSTDIR\upgrade-only.txt" 0 +2'
        '  Goto install_file_conflict'
        '  IfFileExists "$INSTDIR\Extension\payload.txt" 0 +2'
        '  Goto install_file_conflict'
        '  IfFileExists "$INSTDIR\write-native-host-manifest.ps1" 0 +2'
        '  Goto install_file_conflict'
        '  IfFileExists "$INSTDIR\com.beamkeep.host.json" 0 +2'
        '  Goto install_file_conflict'
        '  IfFileExists "$INSTDIR\Uninstall.exe" 0 +2'
        '  Goto install_file_conflict'
        '!macroend'
        '!macro BeamKeepCheckInitialDirectoryCollisions'
        '  IfFileExists "$INSTDIR\Extension" 0 +2'
        '  Goto install_file_conflict'
        '!macroend'
        '!macro BeamKeepCheckInitialRollbackFiles'
        '  IfFileExists "$INSTDIR\payload.txt" initial_rollback_files_remain'
        '  IfFileExists "$INSTDIR\BeamKeep.App.exe" initial_rollback_files_remain'
        '  IfFileExists "$INSTDIR\upgrade-only.txt" initial_rollback_files_remain'
        '  IfFileExists "$INSTDIR\Extension\payload.txt" initial_rollback_files_remain'
        '  IfFileExists "$INSTDIR\write-native-host-manifest.ps1" initial_rollback_files_remain'
        '  IfFileExists "$INSTDIR\com.beamkeep.host.json" initial_rollback_files_remain'
        '!macroend'
        '!macro BeamKeepDeleteInstalledFiles'
        '  Delete "$INSTDIR\payload.txt"'
        '  Delete "$INSTDIR\BeamKeep.App.exe"'
        '  Delete "$INSTDIR\upgrade-only.txt"'
        '  Delete "$INSTDIR\Extension\payload.txt"'
        '!macroend'
        '!macro BeamKeepCheckUninstalledFiles'
        '  IfFileExists "$INSTDIR\payload.txt" uninstall_files_remain'
        '  IfFileExists "$INSTDIR\BeamKeep.App.exe" uninstall_files_remain'
        '  IfFileExists "$INSTDIR\upgrade-only.txt" uninstall_files_remain'
        '  IfFileExists "$INSTDIR\Extension\payload.txt" uninstall_files_remain'
        '!macroend'
        '!macro BeamKeepCheckGeneratedFiles'
        '  IfFileExists "$INSTDIR\com.beamkeep.host.json" uninstall_files_remain'
        '  IfFileExists "$INSTDIR\write-native-host-manifest.ps1" uninstall_files_remain'
        '!macroend'
        '!macro BeamKeepRemoveInstalledDirectories'
        '  RMDir "$INSTDIR\Extension"'
        '!macroend'
    )
    [IO.File]::WriteAllText($failureInclude, [string]::Join([Environment]::NewLine, $macroLines) + [Environment]::NewLine, [Text.UTF8Encoding]::new($false))
    ConvertTo-Json -InputObject @([ordered]@{ file = 'payload.txt' }, [ordered]@{ file = 'BeamKeep.App.exe' }, [ordered]@{ file = 'upgrade-only.txt' }, [ordered]@{ file = 'Extension\payload.txt' }) -Depth 4 | Set-Content -LiteralPath $failureFileList -Encoding utf8NoBOM
    [IO.File]::WriteAllText($failureDirectoryList, "Extension`r`n", [Text.UTF8Encoding]::new($false))
    try {
        Push-Location $repo
        try {
            & $compiler "/DPRODUCT_PACKAGE=$failurePackage" "/DSOURCE_ROOT=$sourceFixture" "/DOUTPUT_FILE=$failureInstaller" "/DUNINSTALL_FILES=$failureInclude" "/DUNINSTALL_FILE_LIST=$failureFileList" "/DINSTALL_DIRECTORY_LIST=$failureDirectoryList" (Join-Path $repo 'installer\BeamKeep.nsi')
            if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $failureInstaller -PathType Leaf)) { throw 'Could not compile the silent manifest-failure regression installer.' }
        } finally { Pop-Location }

        $stateBefore = Get-HiveSnapshot
        $code = Invoke-SilentInstaller $failureInstaller @('/S', "/D=$failureInstallRoot") 'Silent manifest-failure setup' 90000
        if ($code -ne 10) { throw "Expected silent manifest-failure exit code 10, got $code." }
        if ((Get-HiveSnapshot) -cne $stateBefore) { throw 'First-install manifest failure changed registry state.' }
        if (!(Test-Path -LiteralPath $writerMarker -PathType Leaf) -or [IO.File]::ReadAllText($writerMarker) -cne 'writer invoked;') { throw 'The manifest-failure fixture did not invoke its controlled failing writer.' }
        if (Test-Path -LiteralPath $failureInstallRoot) {
            $leftovers = @(Get-ChildItem -LiteralPath $failureInstallRoot -Force -Recurse | ForEach-Object { [IO.Path]::GetRelativePath($failureInstallRoot, $_.FullName) + ' (' + $_.Attributes + ')' })
            throw "First-install manifest failure left the copied payload behind: $([string]::Join(', ', $leftovers))"
        }
        New-Item -ItemType Directory -Path $preexistingInstallRoot | Out-Null
        $stateBefore = Get-HiveSnapshot
        $code = Invoke-SilentInstaller $failureInstaller @('/S', "/D=$preexistingInstallRoot") 'Silent manifest failure with pre-existing empty install root' 90000
        if ($code -ne 10) { throw "Expected silent manifest-failure exit code 10 for an existing root, got $code." }
        if (!(Test-Path -LiteralPath $preexistingInstallRoot -PathType Container) -or @(Get-ChildItem -LiteralPath $preexistingInstallRoot -Force).Count -ne 0) { throw 'Rollback removed or populated a pre-existing empty install root.' }
        if ((Get-HiveSnapshot) -cne $stateBefore) { throw 'Manifest failure with a pre-existing root changed registry state.' }
        Write-Output 'PASS silent manifest failure rolls back payload and preserves an originally empty install root without a dialog or registry writes'

        New-Item -ItemType Directory -Path $upgradeInstallRoot | Out-Null
        $oldAppText = 'original installed application payload'
        $oldWriterText = 'original manifest writer sentinel'
        $oldManifestText = 'original browser host manifest sentinel'
        [IO.File]::WriteAllText((Join-Path $upgradeInstallRoot 'BeamKeep.App.exe'), $oldAppText, [Text.UTF8Encoding]::new($false))
        [IO.File]::WriteAllText((Join-Path $upgradeInstallRoot 'write-native-host-manifest.ps1'), $oldWriterText, [Text.UTF8Encoding]::new($false))
        [IO.File]::WriteAllText((Join-Path $upgradeInstallRoot 'com.beamkeep.host.json'), $oldManifestText, [Text.UTF8Encoding]::new($false))
        $upgradeManifestPath = Join-Path $upgradeInstallRoot 'com.beamkeep.host.json'
        $chromePath = 'Software\Google\Chrome\NativeMessagingHosts\com.beamkeep.host'
        $edgePath = 'Software\Microsoft\Edge\NativeMessagingHosts\com.beamkeep.host'
        $productPath = 'Software\BeamKeep'
        $upgradeArpPath = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep'
        Set-UserString $productPath 'InstallDirectory' $upgradeInstallRoot
        Set-UserString $chromePath '' $upgradeManifestPath
        Set-UserString $edgePath '' $upgradeManifestPath
        Set-UserString $upgradeArpPath 'InstallLocation' $upgradeInstallRoot
        $stateBefore = Get-HiveSnapshot
        $appBefore = (Get-FileHash -LiteralPath (Join-Path $upgradeInstallRoot 'BeamKeep.App.exe') -Algorithm SHA256).Hash
        $windowsPowerShell = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
        & $windowsPowerShell -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File (Join-Path $scriptsFixture 'check-install-path.ps1') -InstallDirectory $upgradeInstallRoot -DirectoryListPath $failureDirectoryList -FileListPath $failureFileList
        if ($LASTEXITCODE -ne 0) { throw "The in-place upgrade path preflight returned $LASTEXITCODE." }
        & $windowsPowerShell -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File (Join-Path $scriptsFixture 'check-uninstall-ready.ps1') -InstallDirectory $upgradeInstallRoot -FileListPath $failureFileList
        if ($LASTEXITCODE -ne 0) { throw "The in-place upgrade process/file preflight returned $LASTEXITCODE." }
        $upgradeBackup = Join-Path $upgradeInstallRoot '.BeamKeepUpgradeBackup'
        & $windowsPowerShell -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File (Join-Path $scriptsFixture 'manage-upgrade-backup.ps1') -Operation Prepare -InstallDirectory $upgradeInstallRoot -FileListPath $failureFileList -BackupDirectory $upgradeBackup
        if ($LASTEXITCODE -ne 0) { throw "The in-place upgrade backup preflight returned $LASTEXITCODE." }
        & $windowsPowerShell -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File (Join-Path $scriptsFixture 'manage-upgrade-backup.ps1') -Operation Rollback -InstallDirectory $upgradeInstallRoot -FileListPath $failureFileList -BackupDirectory $upgradeBackup
        if ($LASTEXITCODE -ne 0) { throw "The in-place upgrade backup verification rollback returned $LASTEXITCODE." }
        [IO.File]::WriteAllText($writerMarker, '', [Text.UTF8Encoding]::new($false))
        $code = Invoke-SilentInstaller $failureInstaller @('/S', "/D=$upgradeInstallRoot") 'Silent upgrade manifest-failure setup' 90000
        if ($code -ne 10) { throw "Expected silent upgrade manifest-failure exit code 10, got $code." }
        if ([IO.File]::ReadAllText($writerMarker) -cne 'writer invoked;') { throw 'The controlled manifest writer did not run during the in-place upgrade failure test.' }
        if ((Get-HiveSnapshot) -cne $stateBefore) { throw 'Upgrade manifest failure changed browser or product registry state.' }
        if ((Get-FileHash -LiteralPath (Join-Path $upgradeInstallRoot 'BeamKeep.App.exe') -Algorithm SHA256).Hash -cne $appBefore -or [IO.File]::ReadAllText((Join-Path $upgradeInstallRoot 'BeamKeep.App.exe')) -cne $oldAppText) { throw 'Upgrade manifest failure did not restore the previous application file.' }
        if ([IO.File]::ReadAllText((Join-Path $upgradeInstallRoot 'write-native-host-manifest.ps1')) -cne $oldWriterText -or [IO.File]::ReadAllText((Join-Path $upgradeInstallRoot 'com.beamkeep.host.json')) -cne $oldManifestText) { throw 'Upgrade manifest failure did not restore the previous writer and host manifest.' }
        foreach ($relative in @('payload.txt','upgrade-only.txt','Extension\payload.txt','.BeamKeepUpgradeBackup')) {
            if (Test-Path -LiteralPath (Join-Path $upgradeInstallRoot $relative)) { throw "Upgrade manifest rollback left a newly introduced path: $relative" }
        }
        if (@(Get-ChildItem -LiteralPath $upgradeInstallRoot -Force).Count -ne 3) { throw 'Upgrade manifest rollback left unexpected files or directories.' }
        Write-Output 'PASS failed in-place upgrade restores replaced files and removes new payload, directories, and backup data'
    } finally {
        if (Test-Path -LiteralPath $failureInstallRoot) { Remove-Item -LiteralPath $failureInstallRoot -Recurse -Force }
        if (Test-Path -LiteralPath $preexistingInstallRoot) {
            if (@(Get-ChildItem -LiteralPath $preexistingInstallRoot -Force).Count -eq 0) { Remove-Item -LiteralPath $preexistingInstallRoot -Force }
            else { Write-Warning "Manifest-failure smoke left a non-empty fixture for inspection: $preexistingInstallRoot" }
        }
        if (Test-Path -LiteralPath $failureInstaller) { Remove-Item -LiteralPath $failureInstaller -Force }
        if (Test-Path -LiteralPath $failurePackage) { Remove-Item -LiteralPath $failurePackage -Recurse -Force }
        if (Test-Path -LiteralPath $writerMarker) { Remove-Item -LiteralPath $writerMarker -Force }
        foreach ($entry in @(
            @{path='Software\Google\Chrome\NativeMessagingHosts\com.beamkeep.host'; name=''; value=$upgradeManifestPath},
            @{path='Software\Microsoft\Edge\NativeMessagingHosts\com.beamkeep.host'; name=''; value=$upgradeManifestPath},
            @{path='Software\BeamKeep'; name='InstallDirectory'; value=$upgradeInstallRoot},
            @{path='Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep'; name='InstallLocation'; value=$upgradeInstallRoot}
        )) {
            if ($entry.value) { Remove-UserStringIfExact $entry.path $entry.name $entry.value }
        }
        if (Test-Path -LiteralPath $upgradeInstallRoot) {
            $expected = @('BeamKeep.App.exe','write-native-host-manifest.ps1','com.beamkeep.host.json')
            $leftovers = @(Get-ChildItem -LiteralPath $upgradeInstallRoot -Force -Recurse | ForEach-Object { [IO.Path]::GetRelativePath($upgradeInstallRoot, $_.FullName) })
            if (@($leftovers | Where-Object { $_ -notin $expected }).Count -eq 0) {
                Remove-Item -LiteralPath $upgradeInstallRoot -Recurse -Force
            } else { Write-Warning "Upgrade-failure smoke left files for inspection: $upgradeInstallRoot" }
        }
        if (Test-Path -LiteralPath $sourceFixture) { Remove-Item -LiteralPath $sourceFixture -Recurse -Force }
    }
}
Test-SilentManifestFailure

function Test-HostRegistrationConflict([string]$RegistryPath, [string]$ManifestValue, [string]$Label) {
    Set-UserString $RegistryPath '' $ManifestValue
    $withConflict = Get-HiveSnapshot
    try {
        $code = Invoke-SilentInstaller $installer @('/S', "/D=$testRoot") "$Label setup"
        if ($code -ne 10) { throw "Expected silent host-registration refusal exit code 10 for $Label, got $code." }
        if (Test-Path -LiteralPath $testRoot) { throw "Setup created the install directory for $Label." }
        if ((Get-HiveSnapshot) -cne $withConflict) { throw "Setup altered registry state for $Label." }
    } finally {
        Remove-UserStringIfExact $RegistryPath '' $ManifestValue
    }
    if ((Get-HiveSnapshot) -cne $priorHive) { throw "The $Label conflict test did not restore its registry fixture." }
    Write-Output "PASS setup refuses an unowned $Label registration without changing it"
}
Test-HostRegistrationConflict 'Software\Google\Chrome\NativeMessagingHosts\com.beamkeep.host' (Join-Path $testRoot 'com.beamkeep.host.json') 'same-path Chrome'
Test-HostRegistrationConflict 'Software\Chromium\NativeMessagingHosts\com.beamkeep.host' 'C:\BeamKeep-smoke-foreign\com.beamkeep.host.json' 'Edge fallback'

# Journal compaction design section 6, option A. A variant installer reads a fixture data folder under
# artifacts, never the real %LOCALAPPDATA%\BeamKeep, so no replay history is touched.
function Test-JournalVersionRefusal {
    $fixtureId = [Guid]::NewGuid().ToString('N')
    $dataFixture = Join-Path $parent ('BeamKeep-journal-data-' + $fixtureId)
    $journalInstaller = Join-Path $parent ('BeamKeep-journal-check-' + $fixtureId + '.exe')
    $segments = Join-Path $dataFixture 'operations-v1\segments'
    $manifestFile = Join-Path $segments 'MANIFEST.json'
    $compiler = Join-Path $repo '.tools\nsis\packages\nsis-tool\3.12.0\tools\Bin\makensis.exe'
    $inputs = @('.cache\BeamKeep-uninstall-files.nsh', '.cache\BeamKeep-uninstall-file-list.json', '.cache\BeamKeep-install-directory-list.txt') | ForEach-Object { Join-Path $repo $_ }
    if (!(Test-Path -LiteralPath $compiler -PathType Leaf)) { throw 'NSIS compiler is unavailable for the journal-version refusal test.' }
    foreach ($nsisInput in $inputs) { if (!(Test-Path -LiteralPath $nsisInput -PathType Leaf)) { throw "Run package.ps1 first: missing $nsisInput" } }
    if (![IO.Path]::GetFullPath($dataFixture).StartsWith([IO.Path]::GetFullPath((Join-Path $repo 'artifacts')) + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Journal fixture escaped artifacts.' }
    function Get-FixtureDigest {
        return [string]::Join([Environment]::NewLine, @(Get-ChildItem -LiteralPath $dataFixture -Force -Recurse | Sort-Object FullName | ForEach-Object {
            $relative = [IO.Path]::GetRelativePath($dataFixture, $_.FullName)
            if ($_.PSIsContainer) { $relative + ':<dir>' } else { $relative + ':' + (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash }
        }))
    }
    function Set-Manifest($Text) {
        if (Test-Path -LiteralPath $manifestFile) { Remove-Item -LiteralPath $manifestFile -Recurse -Force }
        if ($null -ne $Text) { [IO.File]::WriteAllText($manifestFile, $Text, [Text.UTF8Encoding]::new($false)) }
    }
    function Assert-Refused([string]$Label, [switch]$Locked) {
        $hiveBefore = Get-HiveSnapshot
        $dataBefore = if ($Locked) { $null } else { Get-FixtureDigest }
        $code = Invoke-SilentInstaller $journalInstaller @('/S', "/D=$testRoot") "Journal-version setup ($Label)"
        if ($code -ne 14) { throw "Expected journal-version refusal exit code 14 for $Label, got $code." }
        if (Test-Path -LiteralPath $testRoot) { throw "Setup created the install directory for $Label." }
        if ((Get-HiveSnapshot) -cne $hiveBefore) { throw "Setup altered registry state for $Label." }
        if (!$Locked -and (Get-FixtureDigest) -cne $dataBefore) { throw "Setup altered the journal fixture for $Label." }
    }
    # Accepted journals reach the next preflight. A pre-existing ARP value stops setup there with
    # exit code 10, so acceptance is observed without installing anything.
    function Assert-Accepted([string]$Label) {
        $arpPath = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep'
        $valueName = 'BeamKeepSmokeJournalCheckStop'
        $valueText = 'Stops setup after the journal-version check.'
        $dataBefore = Get-FixtureDigest
        Set-UserString $arpPath $valueName $valueText
        try {
            $code = Invoke-SilentInstaller $journalInstaller @('/S', "/D=$testRoot") "Journal-version setup ($Label)"
            if ($code -ne 10) { throw "Expected $Label to pass the journal check and stop at the ARP preflight (exit code 10), got $code." }
            if (Test-Path -LiteralPath $testRoot) { throw "Setup created the install directory for $Label." }
        } finally {
            Remove-UserStringIfExact $arpPath $valueName $valueText
        }
        if ((Get-FixtureDigest) -cne $dataBefore) { throw "Setup altered the journal fixture for $Label." }
        if ((Get-HiveSnapshot) -cne $priorHive) { throw "The $Label journal test did not restore its registry fixture." }
    }
    New-Item -ItemType Directory -Path $segments -Force | Out-Null
    try {
        Push-Location $repo
        try {
            & $compiler "/DPRODUCT_PACKAGE=$package" "/DSOURCE_ROOT=$repo" "/DOUTPUT_FILE=$journalInstaller" "/DUNINSTALL_FILES=$($inputs[0])" "/DUNINSTALL_FILE_LIST=$($inputs[1])" "/DINSTALL_DIRECTORY_LIST=$($inputs[2])" "/DBEAMKEEP_DATA_DIRECTORY=$dataFixture" (Join-Path $repo 'installer\BeamKeep.nsi')
            if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $journalInstaller -PathType Leaf)) { throw 'Could not compile the journal-version regression installer.' }
        } finally { Pop-Location }

        Assert-Accepted 'empty segments folder'
        [IO.File]::WriteAllText((Join-Path $segments 'seg-000001.jsonl'), "{}`n", [Text.UTF8Encoding]::new($false))
        Assert-Accepted 'segment without manifest'
        Set-Manifest '{"journalVersion":2,"segments":[{"name":"seg-000001.jsonl","records":1,"sha256":"00"}],"mac":"00"}'
        Assert-Accepted 'journal v2 manifest'
        Write-Output 'PASS setup accepts journals this version reads (none, unlisted segment, journal v2)'

        foreach ($case in @(
            @{ label = 'journal v3 manifest'; text = '{"journalVersion":3,"segments":[],"mac":"00"}' },
            @{ label = 'journal v20 manifest'; text = '{"journalVersion":20,"segments":[],"mac":"00"}' },
            @{ label = 'case-changed version key'; text = '{"JOURNALVERSION":2,"segments":[],"mac":"00"}' },
            @{ label = 'reformatted manifest'; text = '{ "journalVersion": 2, "segments": [] }' },
            @{ label = 'truncated manifest'; text = '{"journalVersion":2' },
            @{ label = 'empty manifest'; text = '' }
        )) {
            Set-Manifest $case.text
            Assert-Refused $case.label
        }
        Set-Manifest '{"journalVersion":2,"segments":[],"mac":"00"}'
        $lockedBefore = Get-FixtureDigest
        $lock = [IO.File]::Open($manifestFile, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::None)
        try { Assert-Refused 'unreadable manifest' -Locked } finally { $lock.Dispose() }
        if ((Get-FixtureDigest) -cne $lockedBefore) { throw 'Setup altered the journal fixture for unreadable manifest.' }
        Set-Manifest $null
        New-Item -ItemType Directory -Path $manifestFile | Out-Null
        Assert-Refused 'manifest replaced by a folder'
        Write-Output 'PASS setup refuses journals it cannot read with exit code 14 and changes nothing'
    } finally {
        if (Test-Path -LiteralPath $journalInstaller) { Remove-Item -LiteralPath $journalInstaller -Force }
        if (Test-Path -LiteralPath $dataFixture) { Remove-Item -LiteralPath $dataFixture -Recurse -Force }
    }
}
Test-JournalVersionRefusal
try {
function Test-ArpConflict {
    $arpPath = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep'
    $valueName = 'BeamKeepSmokePreexistingValue'
    $valueText = 'Do not replace this existing uninstall-key value.'
    Set-UserString $arpPath $valueName $valueText
    $withConflict = Get-HiveSnapshot
    try {
        $code = Invoke-SilentInstaller $installer @('/S', "/D=$testRoot") 'ARP-conflict setup'
        if ($code -ne 10) { throw "Expected silent ARP-conflict refusal exit code 10, got $code." }
        if (Test-Path -LiteralPath $testRoot) { throw 'Setup created the install directory for an ARP conflict.' }
        if ((Get-HiveSnapshot) -cne $withConflict) { throw 'Setup altered the pre-existing ARP value.' }
    } finally {
        Remove-UserStringIfExact $arpPath $valueName $valueText
    }
    if ((Get-HiveSnapshot) -cne $priorHive) { throw 'The ARP conflict test did not restore its registry fixture.' }
    Write-Output 'PASS setup refuses a pre-existing ARP entry without changing it'
}
Test-ArpConflict
    $code = Invoke-SilentInstaller $installer @('/S', "/D=$testRoot") 'Setup'
    if ($code -ne 0) { throw "Setup failed with exit code $code." }
    foreach ($file in @('BeamKeep.App.exe','BeamKeep.Host.exe','com.beamkeep.host.json','Uninstall.exe','Extension\manifest.json')) {
        if (!(Test-Path -LiteralPath (Join-Path $testRoot $file) -PathType Leaf)) { throw "Installed file missing: $file" }
    }
    $installedReadme = Get-Content -LiteralPath (Join-Path $testRoot 'README.md') -Raw
    if ($installedReadme -notmatch 'unsigned alpha per-user installer is available') { throw 'Installed README does not describe the current alpha setup path.' }
    Write-Output 'PASS installed README matches the current alpha installer availability and limits'
    $manifest = Get-Content -LiteralPath (Join-Path $testRoot 'com.beamkeep.host.json') -Raw | ConvertFrom-Json
    $expectedHost = [IO.Path]::GetFullPath((Join-Path $testRoot 'BeamKeep.Host.exe'))
    $origin = @(Get-Content -LiteralPath (Join-Path $testRoot 'allowed-origins.json') -Raw | ConvertFrom-Json)[0]
    if ($manifest.name -cne 'com.beamkeep.host' -or $manifest.path -cne $expectedHost -or $manifest.type -cne 'stdio' -or @($manifest.allowed_origins).Count -ne 1 -or $manifest.allowed_origins[0] -cne $origin) { throw 'Installed native host manifest did not read back as expected.' }
    Write-Output 'PASS per-user setup wrote a valid installed host manifest'
    $nativeOutput = @(& (Join-Path $PSScriptRoot 'smoke-native-host.ps1') -PackageDirectory $testRoot)
    if (@($nativeOutput | Where-Object { $_ -like 'PASS packaged native host*' }).Count -ne 3) { throw 'Installed native process smoke did not report all three checks.' }
    Write-Output 'PASS installed native host handshake, origin rejection, and truncated-input checks'

    $chrome = Get-KeyRecord ([Microsoft.Win32.RegistryView]::Registry64) 'Software\Google\Chrome\NativeMessagingHosts\com.beamkeep.host'
    $edge = Get-KeyRecord ([Microsoft.Win32.RegistryView]::Registry64) 'Software\Microsoft\Edge\NativeMessagingHosts\com.beamkeep.host'
    $expectedManifest = [IO.Path]::GetFullPath((Join-Path $testRoot 'com.beamkeep.host.json'))
    if ($chrome[''].value -cne $expectedManifest -or $edge[''].value -cne $expectedManifest) { throw 'Chrome/Edge registry did not point at this installation.' }
    foreach ($shortcut in @('BeamKeep.lnk','Uninstall BeamKeep.lnk')) {
        if (!(Test-Path -LiteralPath (Join-Path $startMenu $shortcut))) { throw "Start-menu shortcut missing: $shortcut" }
    }
    $arp = Get-KeyRecord ([Microsoft.Win32.RegistryView]::Registry64) 'Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep'
    if (!$arp -or $arp['InstallLocation'].value -cne $testRoot) { throw 'Per-user uninstall entry is missing or incorrect.' }
    Write-Output 'PASS Chrome/Edge registration, shortcuts, and uninstall entry'

    $appHashBeforeUpgrade = (Get-FileHash -LiteralPath (Join-Path $testRoot 'BeamKeep.App.exe') -Algorithm SHA256).Hash
    $userDataBeforeUpgrade = Get-DataDigest
    $code = Invoke-SilentInstaller $installer @('/S', "/D=$testRoot") 'Successful in-place upgrade' 240000
    if ($code -ne 0) { throw "In-place upgrade failed with exit code $code." }
    if ((Get-FileHash -LiteralPath (Join-Path $testRoot 'BeamKeep.App.exe') -Algorithm SHA256).Hash -cne $appHashBeforeUpgrade) { throw 'Successful in-place upgrade changed an unchanged application payload.' }
    if (Test-Path -LiteralPath (Join-Path $testRoot '.BeamKeepUpgradeBackup')) { throw 'Successful in-place upgrade left its temporary backup behind.' }
    if ((Get-DataDigest) -cne $userDataBeforeUpgrade) { throw 'Successful in-place upgrade changed BeamKeep user settings.' }
    Write-Output 'PASS in-place upgrade backs up the current payload, installs successfully, and removes the backup'

    $readmePath = Join-Path $testRoot 'README.md'
    $heldReadmePath = Join-Path $testRoot 'README-smoke-held.md'
    $readmeLinkSentinel = Join-Path $parent ('external-upgrade-file-' + [Guid]::NewGuid().ToString('N') + '.txt')
    $readmeText = [IO.File]::ReadAllText($readmePath)
    $readmeLinkText = 'A package-file link target must remain untouched.'
    [IO.File]::WriteAllText($readmeLinkSentinel, $readmeLinkText, [Text.UTF8Encoding]::new($false))
    Move-Item -LiteralPath $readmePath -Destination $heldReadmePath
    try {
        New-Item -ItemType SymbolicLink -Path $readmePath -Target $readmeLinkSentinel | Out-Null
        $linkState = Get-HiveSnapshot
        $code = Invoke-SilentInstaller $installer @('/S', "/D=$testRoot") 'Upgrade with a package-file symlink'
        if ($code -ne 10) { throw "Expected unsafe package-file symlink setup refusal exit code 10, got $code." }
        if ([IO.File]::ReadAllText($readmeLinkSentinel) -cne $readmeLinkText -or (Get-HiveSnapshot) -cne $linkState) { throw 'Upgrade followed a package-file symlink or changed registration state.' }
        $readmeLinkItem = Get-Item -LiteralPath $readmePath -Force
        if (!(Test-Path -LiteralPath $readmePath) -or ($readmeLinkItem.Attributes -band [IO.FileAttributes]::ReparsePoint) -eq 0) { throw 'Upgrade changed or removed the package-file symlink fixture.' }
        Write-Output 'PASS upgrade refuses a package-file symlink before extraction and preserves its external target'
    } finally {
        if (Test-Path -LiteralPath $readmePath) {
            $readmeItem = Get-Item -LiteralPath $readmePath -Force
            if (($readmeItem.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { Remove-Item -LiteralPath $readmePath -Force }
            else { throw 'The package-file symlink fixture was replaced; preserving it for inspection.' }
        }
        if (Test-Path -LiteralPath $heldReadmePath) { Move-Item -LiteralPath $heldReadmePath -Destination $readmePath }
        if ((Test-Path -LiteralPath $readmeLinkSentinel -PathType Leaf) -and [IO.File]::ReadAllText($readmeLinkSentinel) -ceq $readmeLinkText) { Remove-Item -LiteralPath $readmeLinkSentinel -Force }
    }

    $chromeHostPath = 'Software\Google\Chrome\NativeMessagingHosts\com.beamkeep.host'
    $edgeHostPath = 'Software\Microsoft\Edge\NativeMessagingHosts\com.beamkeep.host'
    Set-UserStringForView $chromeHostPath '' $expectedManifest ([Microsoft.Win32.RegistryView]::Registry32)
    Set-UserStringForView $edgeHostPath '' $expectedManifest ([Microsoft.Win32.RegistryView]::Registry32)
    $ownedRegistry32Fixture = @(
        @{path=$chromeHostPath; name=''; value=$expectedManifest},
        @{path=$edgeHostPath; name=''; value=$expectedManifest}
    )
    foreach ($path in @($chromeHostPath,$edgeHostPath)) {
        $record32 = Get-KeyRecord ([Microsoft.Win32.RegistryView]::Registry32) $path
        if (!$record32 -or $record32[''].value -cne $expectedManifest) { throw "Could not create an owned Registry32 smoke registration for $path." }
    }
    Write-Output 'PASS owned Chrome/Edge registrations are present in the 32-bit registry view before uninstall'

    $sentinel = Join-Path $testRoot 'BeamKeep-smoke-user-file.txt'
    $sentinelText = 'Keep this unrelated file during uninstall.'
    [IO.File]::WriteAllText($sentinel, $sentinelText, [Text.UTF8Encoding]::new($false))
    $uninstaller = Join-Path $testRoot 'Uninstall.exe'
    $arpPath = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep'
    $arpUserValue = 'BeamKeepSmokeUserValue'
    $arpUserValueText = 'Preserve this unrelated ARP value.'
$arpChildName = 'BeamKeepSmokeSubkey'
    $arpChildValueText = 'Preserve this unrelated ARP subkey.'
    $registryBase = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::CurrentUser, [Microsoft.Win32.RegistryView]::Registry64)
    try {
        $arpWritable = $registryBase.OpenSubKey($arpPath, $true)
        try { $arpWritable.SetValue($arpUserValue, $arpUserValueText, [Microsoft.Win32.RegistryValueKind]::String) } finally { $arpWritable.Dispose() }
        $arpChild = $registryBase.CreateSubKey("$arpPath\$arpChildName")
        try { $arpChild.SetValue('Marker', $arpChildValueText, [Microsoft.Win32.RegistryValueKind]::String) } finally { $arpChild.Dispose() }
} finally { $registryBase.Dispose() }

$extensionPath = Join-Path $testRoot 'Extension'
$heldExtensionPath = Join-Path $testRoot 'Extension-smoke-held'
$uninstallJunctionTarget = Join-Path (Split-Path $testRoot -Parent) ('external-uninstall-' + [Guid]::NewGuid().ToString('N'))
$uninstallJunctionPath = $extensionPath
$uninstallJunctionSentinel = Join-Path $uninstallJunctionTarget 'manifest.json'
$uninstallJunctionText = 'Uninstall must not follow this junction.'
New-Item -ItemType Directory -Path $uninstallJunctionTarget | Out-Null
[IO.File]::WriteAllText($uninstallJunctionSentinel, $uninstallJunctionText, [Text.UTF8Encoding]::new($false))
Move-Item -LiteralPath $extensionPath -Destination $heldExtensionPath
New-Item -ItemType Junction -Path $uninstallJunctionPath -Target $uninstallJunctionTarget | Out-Null
try {
    $junctionState = Get-HiveSnapshot
    $code = Invoke-SilentUninstaller $uninstaller $testRoot 'Uninstall with a junction inside the package'
    if ($code -ne 13) { throw "Expected unsafe-path uninstall refusal exit code 13, got $code." }
    if ((Get-HiveSnapshot) -cne $junctionState -or !(Test-Path -LiteralPath $uninstaller -PathType Leaf)) { throw 'Junction uninstall refusal changed registration or removed the uninstaller.' }
    if ([IO.File]::ReadAllText($uninstallJunctionSentinel) -cne $uninstallJunctionText) { throw 'Uninstaller followed the package junction and changed its external target.' }
    Write-Output 'PASS uninstall refuses a package junction before deleting files or registration'
} finally {
    Remove-TestJunction $uninstallJunctionPath
    if ((Test-Path -LiteralPath $heldExtensionPath -PathType Container) -and !(Test-Path -LiteralPath $extensionPath)) { Move-Item -LiteralPath $heldExtensionPath -Destination $extensionPath }
    if ((Test-Path -LiteralPath $uninstallJunctionSentinel -PathType Leaf) -and [IO.File]::ReadAllText($uninstallJunctionSentinel) -ceq $uninstallJunctionText) { Remove-Item -LiteralPath $uninstallJunctionSentinel -Force }
    if ((Test-Path -LiteralPath $uninstallJunctionTarget) -and @(Get-ChildItem -LiteralPath $uninstallJunctionTarget -Force).Count -eq 0) { Remove-Item -LiteralPath $uninstallJunctionTarget -Force }
}

    $appProcess = Start-Process -FilePath (Join-Path $testRoot 'BeamKeep.App.exe') -WindowStyle Hidden -PassThru
    Start-Sleep -Seconds 2
    $appProcess.Refresh()
    if ($appProcess.HasExited) { throw 'Installed BeamKeep settings app exited before the running-app uninstall test.' }
    $registeredState = Get-HiveSnapshot
    $code = Invoke-SilentUninstaller $uninstaller $testRoot 'Uninstall with BeamKeep running'
    if ($code -ne 11) { throw "Expected running-app uninstall refusal exit code 11, got $code." }
    if ((Get-HiveSnapshot) -cne $registeredState -or !(Test-Path -LiteralPath (Join-Path $testRoot 'BeamKeep.App.exe'))) { throw 'Running-app refusal changed installation or registry state.' }
    if ((Get-KeyRecord ([Microsoft.Win32.RegistryView]::Registry64) $arpPath)[$arpUserValue].value -cne $arpUserValueText) { throw 'Running-app refusal changed the user ARP value.' }
    if ((Get-UserSubkeyValue $arpPath $arpChildName 'Marker') -cne $arpChildValueText) { throw 'Running-app refusal changed the user ARP subkey.' }
    Stop-Process -Id $appProcess.Id -Force
    $appProcess.WaitForExit(10000) | Out-Null
    $appProcess = $null
    Write-Output 'PASS uninstall refuses a running BeamKeep process before changing files or registration'

    $lockedPath = Join-Path $testRoot 'README.md'
    $lockedStream = [IO.File]::Open($lockedPath, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::None)
    try {
        $lockedState = Get-HiveSnapshot
        $code = Invoke-SilentUninstaller $uninstaller $testRoot 'Uninstall with a package file locked'
        if ($code -ne 12) { throw "Expected locked-file uninstall refusal exit code 12, got $code." }
        if ((Get-HiveSnapshot) -cne $lockedState -or !(Test-Path -LiteralPath $lockedPath)) { throw 'Locked-file refusal changed installation or registry state.' }
        Write-Output 'PASS uninstall refuses a locked package file before changing registration'
    } finally {
        $lockedStream.Dispose()
        $lockedStream = $null
    }

    $currentSid = [Security.Principal.WindowsIdentity]::GetCurrent().User
    $folderAclPath = $startMenu
    $folderAclBefore = Get-Acl -LiteralPath $folderAclPath
    $shortcutAclBefore = @{}
    foreach ($shortcut in @('BeamKeep.lnk','Uninstall BeamKeep.lnk')) {
        $shortcutPath = Join-Path $startMenu $shortcut
        $shortcutAclBefore[$shortcutPath] = Get-Acl -LiteralPath $shortcutPath
    }
    try {
        $denyChildDelete = [Security.AccessControl.FileSystemAccessRule]::new($currentSid, [Security.AccessControl.FileSystemRights]::DeleteSubdirectoriesAndFiles, [Security.AccessControl.AccessControlType]::Deny)
        $folderAcl = Get-Acl -LiteralPath $folderAclPath
        [void]$folderAcl.AddAccessRule($denyChildDelete)
        Set-Acl -LiteralPath $folderAclPath -AclObject $folderAcl
        foreach ($shortcutPath in $shortcutAclBefore.Keys) {
            $shortcutAcl = Get-Acl -LiteralPath $shortcutPath
            $denyFileDelete = [Security.AccessControl.FileSystemAccessRule]::new($currentSid, [Security.AccessControl.FileSystemRights]::Delete, [Security.AccessControl.AccessControlType]::Deny)
            [void]$shortcutAcl.AddAccessRule($denyFileDelete)
            Set-Acl -LiteralPath $shortcutPath -AclObject $shortcutAcl
        }
        $lateFailureState = Get-HiveSnapshot
        $code = Invoke-SilentUninstaller $uninstaller $testRoot 'Uninstall with a protected Start-menu shortcut'
        if ($code -ne 12) { throw "Expected late-delete refusal exit code 12, got $code." }
        if ((Get-HiveSnapshot) -cne $lateFailureState -or !(Test-Path -LiteralPath $uninstaller -PathType Leaf)) { throw 'Late uninstall failure removed the retry path or changed registry state.' }
        if (!(Test-Path -LiteralPath (Join-Path $startMenu 'BeamKeep.lnk'))) { throw 'The protected shortcut was unexpectedly removed during late-failure test.' }
        Write-Output 'PASS late uninstall deletion failure keeps the on-disk uninstaller and registration for retry'
    } finally {
        foreach ($shortcutPath in $shortcutAclBefore.Keys) {
            if (Test-Path -LiteralPath $shortcutPath) { Set-Acl -LiteralPath $shortcutPath -AclObject $shortcutAclBefore[$shortcutPath] }
        }
        if (Test-Path -LiteralPath $folderAclPath) { Set-Acl -LiteralPath $folderAclPath -AclObject $folderAclBefore }
    }

    $code = Invoke-SilentUninstaller $uninstaller $testRoot 'Uninstall'
    if ($code -ne 0) { throw "Uninstall failed with exit code $code." }
    foreach ($view in @([Microsoft.Win32.RegistryView]::Registry32,[Microsoft.Win32.RegistryView]::Registry64)) {
        foreach ($path in @($chromeHostPath,$edgeHostPath)) {
            if (Get-KeyRecord $view $path) { throw "Uninstall left an owned browser registration in $view at $path." }
        }
    }
    Write-Output 'PASS uninstall removes exact owned Chrome/Edge host values from both registry views'
    $installedManifest = @(Get-Content -LiteralPath (Join-Path $package 'SHA256SUMS.json') -Raw | ConvertFrom-Json)
    $deadline = [DateTime]::UtcNow.AddSeconds(30)
    $remainingProductFiles = @()
    do {
        $remainingProductFiles = @(
            foreach ($entry in $installedManifest) {
                if (Test-Path -LiteralPath (Join-Path $testRoot $entry.file)) { $entry.file }
            }
            foreach ($file in @('com.beamkeep.host.json','write-native-host-manifest.ps1','Uninstall.exe')) {
                if (Test-Path -LiteralPath (Join-Path $testRoot $file)) { $file }
            }
        )
        if (!$remainingProductFiles.Count) { break }
        Start-Sleep -Milliseconds 250
    } while ([DateTime]::UtcNow -lt $deadline)
    if ($remainingProductFiles.Count) { throw "Uninstall left BeamKeep files: $([string]::Join(', ', $remainingProductFiles))" }
    Start-Sleep -Milliseconds 1200
    if (!(Test-Path -LiteralPath $sentinel -PathType Leaf) -or [IO.File]::ReadAllText($sentinel) -cne $sentinelText) { throw 'Uninstall removed or changed an unrelated file in the install directory.' }
    $remaining = @(Get-ChildItem -LiteralPath $testRoot -Force -Recurse)
    if ($remaining.Count -ne 1 -or $remaining[0].FullName -cne $sentinel) { throw 'Uninstall left BeamKeep files or directories beside the preserved user file.' }
    $arpAfter = Get-KeyRecord ([Microsoft.Win32.RegistryView]::Registry64) $arpPath
    if (!$arpAfter -or $arpAfter[$arpUserValue].value -cne $arpUserValueText) { throw 'Uninstall removed the unrelated ARP value.' }
    if ((Get-UserSubkeyValue $arpPath $arpChildName 'Marker') -cne $arpChildValueText) { throw 'Uninstall removed the unrelated ARP subkey.' }
    $registryBase = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::CurrentUser, [Microsoft.Win32.RegistryView]::Registry64)
    try {
        $arpWritable = $registryBase.OpenSubKey($arpPath, $true)
        try {
            $names = @($arpWritable.GetValueNames())
            if ($names.Count -ne 1 -or $names[0] -cne $arpUserValue) { throw 'Uninstall left unexpected values in the test ARP key.' }
            $arpWritable.DeleteValue($arpUserValue, $false)
        } finally { $arpWritable.Dispose() }
        $childWritable = $registryBase.OpenSubKey("$arpPath\$arpChildName", $true)
        try {
            $childNames = @($childWritable.GetValueNames())
            if ($childNames.Count -ne 1 -or $childNames[0] -cne 'Marker' -or $childWritable.GetValue('Marker') -cne $arpChildValueText -or $childWritable.GetSubKeyNames().Count -ne 0) { throw 'Refusing to remove changed test ARP subkey data.' }
        } finally { $childWritable.Dispose() }
        $registryBase.DeleteSubKey("$arpPath\$arpChildName", $false)
        $arpEmpty = $registryBase.OpenSubKey($arpPath)
        try { $canRemoveArpParent = $arpEmpty.GetValueNames().Count -eq 0 -and $arpEmpty.GetSubKeyNames().Count -eq 0 } finally { $arpEmpty.Dispose() }
        if ($canRemoveArpParent) { $registryBase.DeleteSubKey($arpPath, $false) }
    } finally { $registryBase.Dispose() }
    if ((Get-HiveSnapshot) -cne $priorHive) { throw 'Uninstall did not restore the original per-user registry state after test-owned ARP data was removed.' }
    if ((Get-DataDigest) -cne $priorData) { throw 'Uninstall altered BeamKeep user settings.' }
    if (Test-Path -LiteralPath $startMenu) { throw 'Uninstall left the BeamKeep Start-menu directory behind.' }
    Remove-Item -LiteralPath $sentinel -Force
    Remove-Item -LiteralPath $testRoot -Force
    Write-Output 'PASS uninstall removes BeamKeep files and registration, preserves unrelated files and settings'
} finally {
    if ($appProcess -and !$appProcess.HasExited) {
        Stop-Process -Id $appProcess.Id -Force -ErrorAction SilentlyContinue
        $appProcess.WaitForExit(10000) | Out-Null
    }
    if ($lockedStream) { $lockedStream.Dispose(); $lockedStream = $null }
    foreach ($entry in $ownedRegistry32Fixture) {
        try { Remove-UserStringIfExactForView $entry.path $entry.name $entry.value ([Microsoft.Win32.RegistryView]::Registry32) } catch { Write-Warning 'Installer smoke could not remove its exact Registry32 browser fixture.' }
    }
    if ($arpPath -and $arpUserValue -and $arpUserValueText) {
        try {
            $cleanupBase = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::CurrentUser, [Microsoft.Win32.RegistryView]::Registry64)
            try {
                $cleanupArp = $cleanupBase.OpenSubKey($arpPath, $true)
                if ($cleanupArp) {
                    try {
                        $current = $cleanupArp.GetValue($arpUserValue, $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
                        if ($current -ceq $arpUserValueText) { $cleanupArp.DeleteValue($arpUserValue, $false) }
                    } finally { $cleanupArp.Dispose() }
                    $cleanupChildPath = "$arpPath\$arpChildName"
                    $cleanupChild = $cleanupBase.OpenSubKey($cleanupChildPath, $true)
                    if ($cleanupChild) {
                        try {
                            $childMarker = $cleanupChild.GetValue('Marker', $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
                            if ($childMarker -ceq $arpChildValueText -and $cleanupChild.GetValueNames().Count -eq 1 -and $cleanupChild.GetSubKeyNames().Count -eq 0) {
                                $cleanupChild.DeleteValue('Marker', $false)
                                $cleanupBase.DeleteSubKey($cleanupChildPath, $false)
                            }
                        } finally { $cleanupChild.Dispose() }
                    }
                    $remainingArp = $cleanupBase.OpenSubKey($arpPath)
                    try { $removeArp = $remainingArp -and $remainingArp.GetValueNames().Count -eq 0 -and $remainingArp.GetSubKeyNames().Count -eq 0 } finally { if ($remainingArp) { $remainingArp.Dispose() } }
                    if ($removeArp) { $cleanupBase.DeleteSubKey($arpPath, $false) }
                }
            } finally { $cleanupBase.Dispose() }
        } catch { Write-Warning 'Installer smoke could not remove its exact ARP fixture; inspect the registry test key.' }
    }
    if (Test-Path -LiteralPath $testRoot) {
        $uninstaller = Join-Path $testRoot 'Uninstall.exe'
        if (Test-Path -LiteralPath $uninstaller) {
            try { $null = Invoke-SilentUninstaller $uninstaller $testRoot 'Cleanup uninstall' } catch { Write-Warning 'Installer smoke cleanup needs attention.' }
        }
        if (Test-Path -LiteralPath $sentinel -PathType Leaf) {
            try { if ([IO.File]::ReadAllText($sentinel) -ceq 'Keep this unrelated file during uninstall.') { Remove-Item -LiteralPath $sentinel -Force } } catch {}
        }
        $collisionFile = Join-Path $testRoot 'BeamKeep.App.exe'
        if (Test-Path -LiteralPath $collisionFile -PathType Leaf) {
            try { if ([IO.File]::ReadAllText($collisionFile) -ceq 'Keep this pre-existing file unchanged.') { Remove-Item -LiteralPath $collisionFile -Force } } catch {}
        }
        if (@(Get-ChildItem -LiteralPath $testRoot -Force -Recurse).Count -eq 0) { Remove-Item -LiteralPath $testRoot -Force }
    }
}
