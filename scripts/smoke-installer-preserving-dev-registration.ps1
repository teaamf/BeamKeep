$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath (Split-Path $PSScriptRoot -Parent)
$workspace = Split-Path $PSScriptRoot -Parent
$expectedManifest = [IO.Path]::GetFullPath((Join-Path $workspace 'artifacts\native\com.beamkeep.host.json'))
$registrationPaths = @(
    'Software\Google\Chrome\NativeMessagingHosts\com.beamkeep.host',
    'Software\Microsoft\Edge\NativeMessagingHosts\com.beamkeep.host'
)

function Read-Key([Microsoft.Win32.RegistryHive]$Hive, [Microsoft.Win32.RegistryView]$View, [string]$Path) {
    $base = [Microsoft.Win32.RegistryKey]::OpenBaseKey($Hive, $View)
    try {
        $key = $base.OpenSubKey($Path)
        if (!$key) { return $null }
        try {
            $record = [ordered]@{ Values = [ordered]@{}; Subkeys = @($key.GetSubKeyNames() | Sort-Object) }
            foreach ($name in $key.GetValueNames()) {
                $value = $key.GetValue($name, $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
                $record.Values[$name] = [ordered]@{ Kind = [string]$key.GetValueKind($name); Value = $value }
            }
            return ,$record
        } finally { $key.Dispose() }
    } finally { $base.Dispose() }
}

function Remove-ExactDevKey([Microsoft.Win32.RegistryView]$View, [string]$Path) {
    $base = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::CurrentUser, $View)
    try {
        $key = $base.OpenSubKey($Path, $true)
        if (!$key) { return }
        try {
            if ($key.GetValueNames().Count -ne 1 -or $key.GetValueNames()[0] -cne '' -or $key.GetSubKeyNames().Count -ne 0) { throw "Refusing to remove changed registration key $Path." }
            $current = $key.GetValue('', $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
            if ([string]$current -cne $expectedManifest -or $key.GetValueKind('') -ne [Microsoft.Win32.RegistryValueKind]::String) { throw "Refusing to remove changed registration key $Path." }
        } finally { $key.Dispose() }
        $base.DeleteSubKey($Path, $false)
    } finally { $base.Dispose() }
}

$registrations = @()
foreach ($view in @([Microsoft.Win32.RegistryView]::Registry32, [Microsoft.Win32.RegistryView]::Registry64)) {
    foreach ($path in $registrationPaths) {
        $record = Read-Key ([Microsoft.Win32.RegistryHive]::CurrentUser) $view $path
        if (!$record -or $record.Values.Count -ne 1 -or !$record.Values.Contains('') -or $record.Values[''].Kind -cne 'String' -or [string]$record.Values[''].Value -cne $expectedManifest -or $record.Subkeys.Count -ne 0) {
            throw "BLOCKED: $view $path is not the exact known developer registration. It was left unchanged."
        }
        $registrations += [pscustomobject]@{ View = $view; Path = $path }
    }
}

$hostKeys = @(
    'Software\Google\Chrome\NativeMessagingHosts\com.beamkeep.host',
    'Software\Microsoft\Edge\NativeMessagingHosts\com.beamkeep.host',
    'Software\Chromium\NativeMessagingHosts\com.beamkeep.host'
)
foreach ($hive in @([Microsoft.Win32.RegistryHive]::CurrentUser, [Microsoft.Win32.RegistryHive]::LocalMachine)) {
    foreach ($view in @([Microsoft.Win32.RegistryView]::Registry32, [Microsoft.Win32.RegistryView]::Registry64)) {
        foreach ($path in $hostKeys) {
            $record = Read-Key $hive $view $path
            $isKnownUserKey = $hive -eq [Microsoft.Win32.RegistryHive]::CurrentUser -and $path -ne 'Software\Chromium\NativeMessagingHosts\com.beamkeep.host' -and $record -and $record.Values.Count -eq 1 -and $record.Values.Contains('') -and $record.Values[''].Kind -ceq 'String' -and [string]$record.Values[''].Value -ceq $expectedManifest -and $record.Subkeys.Count -eq 0
            if ($record -and !$isKnownUserKey) { throw "BLOCKED: unrelated or unexpected registration exists at $hive $view $path. Nothing was changed." }
        }
    }
}

$running = @(Get-Process -Name 'BeamKeep.App','BeamKeep.Host' -ErrorAction SilentlyContinue)
if ($running.Count) { throw 'BLOCKED: close BeamKeep app/host processes before running installer smoke.' }

$unregistered = $false
$testError = $null
try {
    $unregistered = $true
    foreach ($registration in $registrations) { Remove-ExactDevKey $registration.View $registration.Path }
    & (Join-Path $workspace 'scripts\smoke-installer.ps1')
} catch {
    $testError = $_
} finally {
    if ($unregistered) {
        $restoreError = $null
        try {
            foreach ($registration in $registrations) {
                $current = Read-Key ([Microsoft.Win32.RegistryHive]::CurrentUser) $registration.View $registration.Path
                if ($current -and ($current.Values.Count -ne 1 -or !$current.Values.Contains('') -or $current.Values[''].Kind -cne 'String' -or [string]$current.Values[''].Value -cne $expectedManifest -or $current.Subkeys.Count -ne 0)) {
                    throw "A different registration appeared during smoke; preserving it: $($registration.View) $($registration.Path)"
                }
            }
            & (Join-Path $workspace 'register-dev-host.ps1')
            foreach ($registration in $registrations) {
                $current = Read-Key ([Microsoft.Win32.RegistryHive]::CurrentUser) $registration.View $registration.Path
                if (!$current -or $current.Values.Count -ne 1 -or !$current.Values.Contains('') -or $current.Values[''].Kind -cne 'String' -or [string]$current.Values[''].Value -cne $expectedManifest -or $current.Subkeys.Count -ne 0) {
                    throw "Developer registration did not restore exactly: $($registration.View) $($registration.Path)"
                }
            }
        } catch { $restoreError = $_.Exception.Message }
        if (!$restoreError) { Write-Output 'Restored the exact Chrome/Edge development registrations.' }
        else {
            if ($testError) { throw "Installer smoke failed: $($testError.Exception.Message). Registry restoration also failed: $restoreError" }
            throw "Installer smoke finished, but exact developer registrations need attention: $restoreError"
        }
    }
}
if ($testError) { throw $testError }
