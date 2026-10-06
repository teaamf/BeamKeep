param([switch]$Unregister)
$ErrorActionPreference = 'Stop'
$package = Join-Path $PSScriptRoot 'artifacts\package\BeamKeep'
$hostExecutable = Join-Path $package 'BeamKeep.Host.exe'
$manifestPath = Join-Path $PSScriptRoot 'artifacts\native\com.beamkeep.host.json'
$extensionId = (Get-Content (Join-Path $PSScriptRoot 'extension\DEV_EXTENSION_ID.txt') -Raw).Trim()
if ($extensionId -notmatch '^[a-p]{32}$') { throw 'Invalid extension identity.' }
if (!$Unregister) {
    if (!(Test-Path $hostExecutable)) { throw 'Run package.ps1 first.' }
    New-Item -ItemType Directory -Path (Split-Path $manifestPath) -Force | Out-Null
    @{name='com.beamkeep.host';description='BeamKeep developer capture host';path=$hostExecutable;type='stdio';allowed_origins=@("chrome-extension://$extensionId/")} | ConvertTo-Json | Set-Content $manifestPath -Encoding utf8NoBOM
}
foreach ($browser in @('Google\Chrome','Microsoft\Edge')) {
    $subkey = "Software\$browser\NativeMessagingHosts\com.beamkeep.host"
    foreach ($view in @([Microsoft.Win32.RegistryView]::Registry64,[Microsoft.Win32.RegistryView]::Registry32)) {
        $base = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::CurrentUser,$view)
        try {
            $existing = $base.OpenSubKey($subkey)
            $prior = if ($existing) { $existing.GetValue(''); $existing.Dispose() } else { $null }
            if ($prior -and $prior -ne $manifestPath) { throw "A different BeamKeep registration exists for $browser. No replacement performed." }
            if ($Unregister) {
                if ($prior -eq $manifestPath) { $base.DeleteSubKey($subkey,$false) }
            } else {
                $key = $base.CreateSubKey($subkey)
                try { $key.SetValue('',$manifestPath,[Microsoft.Win32.RegistryValueKind]::String) } finally { $key.Dispose() }
            }
        } finally { $base.Dispose() }
    }
}
Write-Output $(if ($Unregister) { 'Developer native host registration removed; notes and settings preserved.' } else { 'Developer native host registered for this Windows user. Load extension/dist manually in the browser.' })
