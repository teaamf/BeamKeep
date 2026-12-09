#requires -Version 7.5
[CmdletBinding()]
param(
    [ValidateSet('alpha', 'private-beta', 'rc', 'production')][string]$Stage = 'alpha',
    [string]$PackageDirectory = (Join-Path (Split-Path $PSScriptRoot) 'artifacts\package\BeamKeep'),
    [string]$InstallerPath = (Join-Path (Split-Path $PSScriptRoot) 'artifacts\release\BeamKeep-Setup.exe'),
    [string]$EvidencePath = (Join-Path (Split-Path $PSScriptRoot) 'artifacts\production\release-evidence.json'),
    [switch]$NoReport,
    [switch]$SelfTest
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$workspace = [IO.Path]::GetFullPath((Split-Path $PSScriptRoot))
$outputPath = Join-Path $workspace 'artifacts\production\release-gates.json'
$reportWriteAllowed = !$NoReport
$stages = @('alpha', 'private-beta', 'rc', 'production')
$checks = [Collections.Generic.List[object]]::new()
$runtimePolicy = [ordered]@{ sdkVersion = '10.0.405'; frameworkVersion = '10.0.16'; sdkRollForward = 'disable' }

# This is an inspector, not a build, browser, installer, signing or publishing runner.
# Qualification records are reviewed attestations with hashed proof, not test results
# inferred from file names, prose, process-level smoke, or a CI provider's status.
$requirements = [ordered]@{
    'build-and-tests' = @('release-build', 'core-tests', 'windows-tests', 'extension-tests', 'package-verification')
    'native-process-smoke' = @('handshake', 'unapproved-origin', 'truncated-frame', 'clean-stdout')
    'stable-chrome' = @('context-menu', 'keyboard-command', 'native-note-delivery', 'browser-restart', 'worker-suspension', 'unknown-no-resend')
    'stable-edge' = @('context-menu', 'keyboard-command', 'native-note-delivery', 'browser-restart', 'worker-suspension', 'unknown-no-resend')
    'filesystem-security' = @('authorization-boundary', 'reparse-points', 'hardlinks', 'ads-and-traversal', 'parent-swap-race', 'concurrent-writers', 'failure-injection', 'no-outside-write')
    'privacy' = @('capture-canaries', 'url-canaries', 'diagnostic-scan', 'crash-and-error-paths', 'no-network-egress', 'retention-and-expiry')
    'accessibility' = @('keyboard-setup', 'keyboard-recovery', 'screen-reader', 'uia-names-and-states', 'focus-and-contrast', 'dpi-100-to-200')
    'installer-lifecycle' = @('clean-profile', 'standard-user', 'install', 'upgrade', 'rollback', 'uninstall', 'preserve-settings-and-vault', 'preserve-unrelated-registration')
    'delivery-semantics' = @('confirmed-readback', 'partial-and-unknown', 'no-automatic-retry', 'local-app-open-and-closed')
    'sbom-and-dependencies' = @('sbom', 'third-party-notices', 'locked-dependencies', 'license-review', 'vulnerability-review')
    'product-support-review' = @('contract-and-version-matrix', 'setup-and-recovery-help', 'privacy-text', 'compatibility-claim-limits', 'known-limitations')
    'stop-ship-review' = @('no-unauthorized-write', 'no-secret-in-diagnostics', 'no-resend-after-unknown', 'standard-user-only', 'no-destructive-conflict', 'no-open-critical-or-high', 'installer-ownership', 'no-false-success')
    'external-security-review' = @('independent-review', 'no-open-critical-or-high', 'protocol-and-filesystem', 'installer-ownership')
    'update-and-rollback' = @('upgrade', 'failed-update', 'rollback', 'settings-migration', 'channel-policy')
    'rc-signoff' = @('candidate-identity', 'qualification-review', 'no-stop-ship-findings')
    'chrome-store-approval' = @('approved-listing', 'published-identity', 'privacy-and-permissions')
    'edge-store-approval' = @('approved-listing', 'published-identity', 'privacy-and-permissions')
    'distribution-approval' = @('trusted-channel', 'published-artifact-hash', 'support-and-incident-process', 'signing-and-reputation-messaging')
    'post-distribution-smoke' = @('distributed-download-hash', 'standard-user-install', 'stable-chrome-capture', 'stable-edge-capture', 'native-registration', 'note-readback', 'uninstall-preservation')
}
$betaEvidence = @('build-and-tests', 'native-process-smoke', 'stable-chrome', 'stable-edge', 'filesystem-security', 'privacy', 'accessibility', 'installer-lifecycle', 'delivery-semantics', 'sbom-and-dependencies', 'product-support-review', 'stop-ship-review')
$rcEvidence = @('external-security-review', 'update-and-rollback', 'rc-signoff')
$productionEvidence = @('chrome-store-approval', 'edge-store-approval', 'distribution-approval', 'post-distribution-smoke')
$independentEvidence = @('stable-chrome', 'stable-edge', 'filesystem-security', 'privacy', 'accessibility', 'installer-lifecycle', 'delivery-semantics', 'stop-ship-review') + $rcEvidence + $productionEvidence

function Add-Check([string]$Id, [string]$Status, [string]$Code, [string]$Summary, $Details = $null) {
    $checks.Add([ordered]@{ id = $Id; status = $Status; reasonCode = $Code; summary = $Summary; details = $Details })
}
function Get-AggregateStatus($Statuses) {
    if (@($Statuses | Where-Object { $_ -eq 'failed' }).Count) { return 'failed' }
    if (@($Statuses).Count -eq 0 -or @($Statuses | Where-Object { $_ -ne 'pass' }).Count) { return 'unqualified' }
    return 'pass'
}
function Assert-RelativePath([string]$Path) {
    if ([string]::IsNullOrWhiteSpace($Path) -or [IO.Path]::IsPathRooted($Path) -or $Path -match '[:\x00-\x1f]' -or $Path -match '(^|[\\/])(\.|\.\.|)([\\/]|$)' -or $Path -match '[. ]([\\/]|$)') { throw 'unsafe_relative_path' }
    return $Path.Replace('/', [IO.Path]::DirectorySeparatorChar)
}
function Assert-WorkspacePath([string]$Path) {
    $full = [IO.Path]::GetFullPath($Path)
    if (!$full.StartsWith($workspace + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'path_outside_workspace' }
    $cursor = $full
    while ($cursor) {
        if (Test-Path -LiteralPath $cursor) {
            if (([IO.File]::GetAttributes($cursor) -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw 'reparse_point' }
        }
        $parent = [IO.Path]::GetDirectoryName($cursor)
        if ($parent -eq $cursor) { break }
        $cursor = $parent
    }
    return $full
}
function Get-Sha256([string]$Path) { return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant() }
function Assert-Fields($Value, [string[]]$Required, [string[]]$Optional = @()) {
    if ($Value -isnot [Collections.IDictionary]) { throw 'object_required' }
    foreach ($field in $Required) { if (!$Value.Contains($field)) { throw "missing_field_$field" } }
    foreach ($field in $Value.Keys) { if ($field -cnotin ($Required + $Optional)) { throw 'unknown_field' } }
}
function Assert-JsonKeys($Element) {
    if ($Element.ValueKind -eq [Text.Json.JsonValueKind]::Object) {
        $names = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
        foreach ($property in $Element.EnumerateObject()) {
            if (!$names.Add($property.Name)) { throw 'duplicate_json_key' }
            Assert-JsonKeys $property.Value
        }
    } elseif ($Element.ValueKind -eq [Text.Json.JsonValueKind]::Array) {
        foreach ($child in $Element.EnumerateArray()) { Assert-JsonKeys $child }
    }
}
function ConvertFrom-StrictJson([string]$Raw) {
    $document = [Text.Json.JsonDocument]::Parse($Raw)
    try { Assert-JsonKeys $document.RootElement } finally { $document.Dispose() }
    # Keep JSON timestamps as strings for strict UTC validation, and preserve
    # arrays with zero or one element instead of PowerShell unwrapping them.
    return ,(ConvertFrom-Json -InputObject $Raw -AsHashtable -Depth 64 -NoEnumerate -DateKind String)
}
function Read-Json([string]$Path) { return ,(ConvertFrom-StrictJson ([IO.File]::ReadAllText($Path))) }
function Assert-PeFile([string]$Path) {
    $stream = [IO.File]::Open($Path, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::Read)
    try {
        $reader = [IO.BinaryReader]::new($stream)
        if ($stream.Length -lt 64 -or $reader.ReadUInt16() -ne 0x5a4d) { throw 'invalid_pe_header' }
        $stream.Position = 0x3c
        $peOffset = $reader.ReadUInt32()
        if ($peOffset -gt ($stream.Length - 6)) { throw 'invalid_pe_offset' }
        $stream.Position = $peOffset
        if ($reader.ReadUInt32() -ne 0x00004550 -or $reader.ReadUInt16() -notin @(0x8664, 0x014c)) { throw 'invalid_windows_executable' }
    } finally { $stream.Dispose() }
}
function Get-ExtensionIdFromKey([string]$Key) {
    $bytes = [Convert]::FromBase64String($Key)
    $digest = [Security.Cryptography.SHA256]::HashData($bytes)
    $result = [Text.StringBuilder]::new()
    foreach ($byte in $digest[0..15]) {
        $null = $result.Append([char](97 + ($byte -shr 4)))
        $null = $result.Append([char](97 + ($byte -band 15)))
    }
    return $result.ToString()
}
function Assert-ShippedFrameworks($Config, [string[]]$ExpectedNames) {
    if ($Config -isnot [Collections.IDictionary] -or !$Config.Contains('runtimeOptions') -or $Config.runtimeOptions -isnot [Collections.IDictionary] -or !$Config.runtimeOptions.Contains('includedFrameworks') -or $Config.runtimeOptions.includedFrameworks -isnot [array]) { throw 'self_contained_runtime_evidence_missing' }
    $frameworks = $Config.runtimeOptions.includedFrameworks
    if ($frameworks.Count -ne $ExpectedNames.Count) { throw 'shipped_framework_set_mismatch' }
    $names = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($framework in $frameworks) {
        Assert-Fields $framework @('name', 'version')
        if ($framework.name -cnotin $ExpectedNames -or !$names.Add($framework.name)) { throw 'shipped_framework_set_mismatch' }
        if ($framework.version -cne $runtimePolicy.frameworkVersion) { throw 'shipped_runtime_version_mismatch' }
    }
    foreach ($name in $ExpectedNames) { if (!$names.Contains($name)) { throw 'shipped_framework_set_mismatch' } }
}
function Assert-Binding($Binding, $Actual) {
    Assert-Fields $Binding @('packageInventorySha256', 'installerSha256', 'extensionManifestSha256')
    foreach ($field in @('packageInventorySha256', 'installerSha256', 'extensionManifestSha256')) {
        if ($Binding[$field] -isnot [string] -or $Binding[$field] -cnotmatch '^[a-f0-9]{64}$' -or !$Actual[$field] -or $Binding[$field] -cne $Actual[$field]) { throw 'artifact_binding_mismatch' }
    }
}
function Assert-Record($Record, [string]$Id, $Binding, $Actual, [string[]]$OriginIds, $ProductionIds) {
    Assert-Fields $Record @('id', 'result') @('reasonCode', 'artifactBinding', 'performedAtUtc', 'executor', 'reviewer', 'independent', 'environment', 'cases', 'files', 'details')
    if ($Record.id -cne $Id -or $Record.result -cnotin @('pass', 'failed', 'unqualified')) { throw 'invalid_record_identity_or_result' }
    if ($Record.result -eq 'unqualified') { return 'unqualified' }
    Assert-Fields $Record @('id', 'result', 'artifactBinding', 'performedAtUtc', 'executor', 'reviewer', 'independent', 'environment', 'cases', 'files', 'details') @('reasonCode')
    Assert-Binding $Record.artifactBinding $Actual
    Assert-Binding $Binding $Actual
    if ($Record.performedAtUtc -isnot [string] -or $Record.performedAtUtc -cnotmatch '^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(\.\d+)?Z$') { throw 'invalid_evidence_time' }
    $performed = [DateTimeOffset]::Parse($Record.performedAtUtc, [Globalization.CultureInfo]::InvariantCulture)
    if ($performed -gt [DateTimeOffset]::UtcNow.AddMinutes(5)) { throw 'evidence_from_future' }
    if ($Record.executor -isnot [string] -or $Record.reviewer -isnot [string] -or [string]::IsNullOrWhiteSpace($Record.executor) -or [string]::IsNullOrWhiteSpace($Record.reviewer) -or $Record.independent -isnot [bool]) { throw 'missing_review_provenance' }
    if ($Id -in $independentEvidence -and (!$Record.independent -or $Record.executor.Trim().Equals($Record.reviewer.Trim(), [StringComparison]::OrdinalIgnoreCase))) { throw 'independent_review_required' }
    Assert-Fields $Record.environment @('os', 'osVersion', 'architecture', 'isolated')
    if ($Record.environment.os -cne 'Windows' -or [string]::IsNullOrWhiteSpace($Record.environment.osVersion) -or $Record.environment.architecture -cne 'x64' -or $Record.environment.isolated -isnot [bool]) { throw 'invalid_environment' }
    if ($Id -eq 'installer-lifecycle' -and !$Record.environment.isolated) { throw 'clean_isolated_environment_required' }
    if ($Record.cases -isnot [array] -or !$Record.cases.Count -or $Record.files -isnot [array] -or !$Record.files.Count -or $Record.details -isnot [Collections.IDictionary]) { throw 'missing_case_or_file_evidence' }
    $caseNames = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $caseStatuses = [Collections.Generic.List[string]]::new()
    foreach ($case in $Record.cases) {
        Assert-Fields $case @('id', 'result')
        if ($case.id -cnotin $requirements[$Id] -or !$caseNames.Add($case.id) -or $case.result -cnotin @('pass', 'failed', 'unqualified')) { throw 'invalid_case_evidence' }
        $caseStatuses.Add($case.result)
    }
    foreach ($requiredCase in $requirements[$Id]) { if (!$caseNames.Contains($requiredCase)) { throw 'required_case_missing' } }
    $proofPaths = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($file in $Record.files) {
        Assert-Fields $file @('path', 'sha256')
        $relative = Assert-RelativePath $file.path
        if (!$proofPaths.Add($relative) -or $file.sha256 -isnot [string] -or $file.sha256 -cnotmatch '^[a-f0-9]{64}$') { throw 'invalid_proof_file' }
        $path = Assert-WorkspacePath (Join-Path $workspace $relative)
        if ($path.Equals($outputPath, [StringComparison]::OrdinalIgnoreCase)) { throw 'proof_file_is_generated_report' }
        if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw 'proof_file_missing' }
        if ((Get-Sha256 $path) -cne $file.sha256) { throw 'proof_file_hash_mismatch' }
    }
    if ($Id -in @('stable-chrome', 'stable-edge')) {
        Assert-Fields $Record.details @('browser', 'channel', 'version', 'extensionId', 'realBrowser', 'nativeHostRegistered')
        $expectedBrowser = if ($Id -eq 'stable-chrome') { 'chrome' } else { 'edge' }
        if ($Record.details.browser -cne $expectedBrowser -or $Record.details.channel -cne 'stable' -or $Record.details.version -cnotmatch '^\d+\.\d+\.\d+\.\d+$' -or $Record.details.realBrowser -isnot [bool] -or !$Record.details.realBrowser -or $Record.details.nativeHostRegistered -isnot [bool] -or !$Record.details.nativeHostRegistered -or $Record.details.extensionId -cnotin $OriginIds) { throw 'real_stable_browser_required' }
    } elseif ($Id -in @('chrome-store-approval', 'edge-store-approval')) {
        Assert-Fields $Record.details @('browser', 'extensionId', 'listingUrl', 'approvalReference', 'approved')
        $browser = if ($Id -eq 'chrome-store-approval') { 'chrome' } else { 'edge' }
        $listing = $null
        $storeHost = if ($browser -eq 'chrome') { 'chromewebstore.google.com' } else { 'microsoftedge.microsoft.com' }
        if (!$ProductionIds.Contains($browser) -or $Record.details.browser -cne $browser -or $Record.details.extensionId -cne $ProductionIds[$browser] -or $Record.details.extensionId -cnotin $OriginIds -or $Record.details.approved -isnot [bool] -or !$Record.details.approved -or [string]::IsNullOrWhiteSpace($Record.details.approvalReference) -or ![Uri]::TryCreate($Record.details.listingUrl, [UriKind]::Absolute, [ref]$listing) -or $listing.Scheme -cne 'https' -or $listing.Host -cne $storeHost -or $listing.AbsolutePath -cnotmatch ('/' + [Regex]::Escape($Record.details.extensionId) + '/?$')) { throw 'store_approval_required' }
    } elseif ($Id -eq 'stop-ship-review') {
        Assert-Fields $Record.details @('openCritical', 'openHigh', 'openStopShip')
        foreach ($count in @('openCritical', 'openHigh', 'openStopShip')) {
            if (($Record.details[$count] -isnot [long] -and $Record.details[$count] -isnot [int]) -or $Record.details[$count] -lt 0) { throw 'invalid_stop_ship_count' }
            if ($Record.details[$count] -ne 0) { return 'failed' }
        }
    } elseif ($Id -eq 'external-security-review') {
        Assert-Fields $Record.details @('external', 'openCritical', 'openHigh')
        if ($Record.details.external -isnot [bool] -or !$Record.details.external -or $Record.details.openCritical -isnot [long] -and $Record.details.openCritical -isnot [int] -or $Record.details.openHigh -isnot [long] -and $Record.details.openHigh -isnot [int]) { throw 'external_review_required' }
        if ($Record.details.openCritical -ne 0 -or $Record.details.openHigh -ne 0) { return 'failed' }
    } elseif ($Id -eq 'post-distribution-smoke') {
        Assert-Fields $Record.details @('downloadUrl', 'downloadedInstallerSha256', 'installedPackageInventorySha256', 'chromeVersion', 'edgeVersion', 'chromeExtensionId', 'edgeExtensionId', 'realStableBrowsers', 'standardUser')
        $download = $null
        if (![Uri]::TryCreate($Record.details.downloadUrl, [UriKind]::Absolute, [ref]$download) -or $download.Scheme -cne 'https' -or $Record.details.downloadedInstallerSha256 -cne $Actual.installerSha256 -or $Record.details.installedPackageInventorySha256 -cne $Actual.packageInventorySha256 -or $Record.details.chromeVersion -cnotmatch '^\d+\.\d+\.\d+\.\d+$' -or $Record.details.edgeVersion -cnotmatch '^\d+\.\d+\.\d+\.\d+$' -or !$ProductionIds.Contains('chrome') -or !$ProductionIds.Contains('edge') -or $Record.details.chromeExtensionId -cne $ProductionIds.chrome -or $Record.details.edgeExtensionId -cne $ProductionIds.edge -or $Record.details.realStableBrowsers -isnot [bool] -or !$Record.details.realStableBrowsers -or $Record.details.standardUser -isnot [bool] -or !$Record.details.standardUser) { throw 'distributed_artifact_smoke_required' }
    } elseif ($Record.details.Count -ne 0) { throw 'unexpected_details_field' }
    $caseStatus = Get-AggregateStatus $caseStatuses
    if ($Record.result -eq 'pass' -and $caseStatus -ne 'pass') { throw 'pass_conflicts_with_cases' }
    if ($Record.result -eq 'failed' -and $caseStatus -ne 'failed') { throw 'failure_without_failed_case' }
    return $Record.result
}

if ($SelfTest) {
    $assertions = 0
    function Assert-Test([bool]$Condition) { if (!$Condition) { throw 'release_verifier_self_test_failed' }; $script:assertions++ }
    function Assert-Rejected([scriptblock]$Action, [string]$Code) {
        $rejected = $false
        try { & $Action | Out-Null } catch { $rejected = $_.Exception.Message -ceq $Code }
        Assert-Test $rejected
    }
    Assert-Test ((Get-AggregateStatus @('pass', 'unqualified')) -eq 'unqualified')
    Assert-Test ((Get-AggregateStatus @('failed', 'unqualified')) -eq 'failed')
    Assert-Test ((Get-AggregateStatus @('pass', 'pass')) -eq 'pass')
    $singleArray = ConvertFrom-StrictJson '["one"]'
    Assert-Test ($singleArray -is [array] -and $singleArray.Count -eq 1 -and $singleArray[0] -ceq 'one')
    $emptyArray = ConvertFrom-StrictJson '[]'
    Assert-Test ($emptyArray -is [array] -and $emptyArray.Count -eq 0)
    foreach ($unsafe in @('../secret', 'C:\secret', 'proof:stream', 'a//b', 'a/../b', 'trailing.')) { Assert-Rejected { Assert-RelativePath $unsafe } 'unsafe_relative_path' }
    Assert-Test ((Assert-RelativePath 'artifacts/proof.json') -eq 'artifacts\proof.json')
    $hash = '1' * 64
    $actual = @{ packageInventorySha256 = $hash; installerSha256 = $hash; extensionManifestSha256 = $hash }
    $wrong = @{ packageInventorySha256 = $hash; installerSha256 = ('2' * 64); extensionManifestSha256 = $hash }
    Assert-Rejected { Assert-Binding $wrong $actual } 'artifact_binding_mismatch'
    $parsed = [Text.Json.JsonDocument]::Parse('{"id":1,"ID":2}')
    try { Assert-Rejected { Assert-JsonKeys $parsed.RootElement } 'duplicate_json_key' } finally { $parsed.Dispose() }
    $record = @{ id = 'stable-chrome'; result = 'pass'; artifactBinding = $actual; performedAtUtc = '2020-01-01T00:00:00Z'; executor = 'fixture-operator'; reviewer = 'fixture-reviewer'; independent = $true; environment = @{ os = 'Windows'; osVersion = 'fixture'; architecture = 'x64'; isolated = $true }; cases = @($requirements['stable-chrome'] | ForEach-Object { @{ id = $_; result = 'pass' } }); files = @(@{ path = 'scripts/verify-release.ps1'; sha256 = (Get-Sha256 $PSCommandPath) }); details = @{ browser = 'chrome'; channel = 'testing'; version = '1.2.3.4'; extensionId = ('a' * 32); realBrowser = $true; nativeHostRegistered = $true } }
    Assert-Rejected { Assert-Record $record 'stable-chrome' $actual $actual @(('a' * 32)) @{} } 'real_stable_browser_required'
    $record.details.channel = 'stable'; $record.independent = $false
    Assert-Rejected { Assert-Record $record 'stable-chrome' $actual $actual @(('a' * 32)) @{} } 'independent_review_required'
    $record.independent = $true; $record.files[0].sha256 = $hash
    Assert-Rejected { Assert-Record $record 'stable-chrome' $actual $actual @(('a' * 32)) @{} } 'proof_file_hash_mismatch'
    $record.files[0].sha256 = Get-Sha256 $PSCommandPath; $record.cases[0].result = 'failed'
    Assert-Rejected { Assert-Record $record 'stable-chrome' $actual $actual @(('a' * 32)) @{} } 'pass_conflicts_with_cases'
    $record.result = 'failed'
    Assert-Test ((Assert-Record $record 'stable-chrome' $actual $actual @(('a' * 32)) @{}) -ceq 'failed')
    $record.result = 'pass'; $record.cases[0].result = 'pass'
    Assert-Test ((Assert-Record $record 'stable-chrome' $actual $actual @(('a' * 32)) @{}) -ceq 'pass')
    $roundTrip = ConvertFrom-StrictJson ($record | ConvertTo-Json -Depth 64)
    Assert-Test ($roundTrip.performedAtUtc -is [string] -and $roundTrip.performedAtUtc -ceq '2020-01-01T00:00:00Z')
    Assert-Test ((Assert-Record $roundTrip 'stable-chrome' $actual $actual @(('a' * 32)) @{}) -ceq 'pass')
    $roundTrip.performedAtUtc = [DateTime]::UtcNow.AddHours(1).ToString('yyyy-MM-ddTHH:mm:ssZ')
    Assert-Rejected { Assert-Record $roundTrip 'stable-chrome' $actual $actual @(('a' * 32)) @{} } 'evidence_from_future'
    $roundTrip.performedAtUtc = '2020-01-01T00:00:00+00:00'
    Assert-Rejected { Assert-Record $roundTrip 'stable-chrome' $actual $actual @(('a' * 32)) @{} } 'invalid_evidence_time'
    $record.reviewer = ' FIXTURE-OPERATOR '
    Assert-Rejected { Assert-Record $record 'stable-chrome' $actual $actual @(('a' * 32)) @{} } 'independent_review_required'
    Assert-Test ((Assert-Record @{ id = 'stable-chrome'; result = 'unqualified' } 'stable-chrome' $actual $actual @() @{}) -ceq 'unqualified')
    $runtimeFixture = @{ runtimeOptions = @{ includedFrameworks = @(@{ name = 'Microsoft.NETCore.App'; version = $runtimePolicy.frameworkVersion }, @{ name = 'Microsoft.WindowsDesktop.App'; version = $runtimePolicy.frameworkVersion }) } }
    Assert-ShippedFrameworks $runtimeFixture @('Microsoft.NETCore.App', 'Microsoft.WindowsDesktop.App')
    Assert-Test $true
    $runtimeFixture.runtimeOptions.includedFrameworks[0].version = '10.0.11'
    Assert-Rejected { Assert-ShippedFrameworks $runtimeFixture @('Microsoft.NETCore.App', 'Microsoft.WindowsDesktop.App') } 'shipped_runtime_version_mismatch'
    $runtimeFixture.runtimeOptions.includedFrameworks[0].version = $runtimePolicy.frameworkVersion
    Assert-Rejected { Assert-ShippedFrameworks $runtimeFixture @('Microsoft.NETCore.App') } 'shipped_framework_set_mismatch'
    $runtimeFixture.runtimeOptions.includedFrameworks[1].name = 'Microsoft.NETCore.App'
    Assert-Rejected { Assert-ShippedFrameworks $runtimeFixture @('Microsoft.NETCore.App', 'Microsoft.WindowsDesktop.App') } 'shipped_framework_set_mismatch'
    Write-Output "PASS $assertions release-verifier self-test assertions. Synthetic schema tests only; no release qualification or report was created."
    exit 0
}

$binding = [ordered]@{ packageInventorySha256 = $null; installerSha256 = $null; extensionManifestSha256 = $null }
$artifactFacts = [ordered]@{ packageFileCount = 0; packageIntegrity = 'unqualified'; packageDirectory = $null; installerPath = $null; extensionVersion = $null; nativeOrigins = @(); originKind = 'unknown'; developmentExtensionId = $null; productionExtensionIds = @{}; signatures = @(); runtimePolicy = $runtimePolicy; shippedFrameworks = [ordered]@{} }
$originIds = @(); $productionIds = @{}; $evidence = $null
$packageVerified = $false; $package = $null; $installer = $null; $extension = $null; $verifiedHashes = @{}
try {
    $package = Assert-WorkspacePath $PackageDirectory
    if (!(Test-Path -LiteralPath $package -PathType Container)) { throw 'package_missing' }
    $artifactFacts.packageDirectory = [IO.Path]::GetRelativePath($workspace, $package)
    $inventoryPath = Join-Path $package 'SHA256SUMS.json'
    if (!(Test-Path -LiteralPath $inventoryPath -PathType Leaf)) { throw 'inventory_missing' }
    $inventory = Read-Json $inventoryPath
    if ($inventory -isnot [array] -or !$inventory.Count) { throw 'invalid_inventory' }
    $binding.packageInventorySha256 = Get-Sha256 $inventoryPath
    $names = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($entry in $inventory) {
        Assert-Fields $entry @('file', 'Hash')
        $relative = Assert-RelativePath $entry.file
        if ($relative -ieq 'SHA256SUMS.json' -or !$names.Add($relative) -or $entry.Hash -isnot [string] -or $entry.Hash -notmatch '^[a-fA-F0-9]{64}$') { throw 'invalid_inventory_entry' }
        $path = Assert-WorkspacePath (Join-Path $package $relative)
        if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw 'payload_file_missing' }
        if ((Get-Sha256 $path) -ine $entry.Hash) { throw 'payload_hash_mismatch' }
        $verifiedHashes[$relative] = $entry.Hash
    }
    $items = @(Get-ChildItem -LiteralPath $package -Force -Recurse)
    if (@($items | Where-Object { ($_.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0 }).Count) { throw 'package_reparse_point' }
    $payloadFiles = @($items | Where-Object { !$_.PSIsContainer -and $_.FullName -ine $inventoryPath })
    if ($payloadFiles.Count -ne $names.Count) { throw 'payload_inventory_mismatch' }
    foreach ($file in $payloadFiles) { if (!$names.Contains([IO.Path]::GetRelativePath($package, $file.FullName))) { throw 'unlisted_payload_file' } }
    if ((Get-Sha256 $inventoryPath) -cne $binding.packageInventorySha256) { throw 'inventory_changed_during_verification' }
    $artifactFacts.packageFileCount = $payloadFiles.Count
    $artifactFacts.packageIntegrity = 'pass'; $packageVerified = $true
    Add-Check 'package-integrity' 'pass' 'exact_inventory_verified' 'Every payload file matches the package SHA-256 inventory; unlisted files and reparse points are rejected.' @{ fileCount = $payloadFiles.Count }
} catch {
    $code = $_.Exception.Message
    $status = if ($code -in @('package_missing', 'inventory_missing')) { 'unqualified' } else { 'failed' }
    $artifactFacts.packageIntegrity = $status
    Add-Check 'package-integrity' $status $code 'The package could not establish an exact trusted local file inventory.'
}
try {
    if (!$packageVerified) { throw 'verified_package_required' }
    foreach ($relative in @('BeamKeep.App.exe', 'BeamKeep.Host.exe', 'BeamKeep.App.dll', 'BeamKeep.Host.dll', 'Extension\manifest.json', 'Extension\background.js', 'Extension\popup.js', 'allowed-origins.json')) {
        if (!(Test-Path -LiteralPath (Join-Path $package $relative) -PathType Leaf)) { throw 'build_output_missing' }
    }
    Assert-PeFile (Join-Path $package 'BeamKeep.App.exe'); Assert-PeFile (Join-Path $package 'BeamKeep.Host.exe')
    $extension = Read-Json (Join-Path $package 'Extension\manifest.json')
    if (!$extension.Contains('manifest_version') -or $extension.manifest_version -ne 3 -or !$extension.Contains('version') -or $extension.version -cnotmatch '^\d+\.\d+\.\d+$' -or !$extension.Contains('permissions') -or 'nativeMessaging' -cnotin $extension.permissions) { throw 'invalid_extension_build_output' }
    $binding.extensionManifestSha256 = Get-Sha256 (Join-Path $package 'Extension\manifest.json')
    $artifactFacts.extensionVersion = $extension.version
    Add-Check 'build-output-inventory' 'pass' 'packaged_outputs_present' 'Verified Windows executables and required extension outputs exist. This does not assert a fresh source build or passing tests.'
} catch {
    $status = if ($_.Exception.Message -in @('verified_package_required', 'build_output_missing')) { 'unqualified' } else { 'failed' }
    Add-Check 'build-output-inventory' $status $_.Exception.Message 'A complete verified set of build outputs is unavailable.'
}
try {
    if (!$packageVerified) { throw 'verified_package_required' }
    $sdkPinPath = Assert-WorkspacePath (Join-Path $workspace 'global.json')
    if (!(Test-Path -LiteralPath $sdkPinPath -PathType Leaf)) { throw 'sdk_policy_unavailable' }
    $sdkPin = Read-Json $sdkPinPath
    if ($sdkPin -isnot [Collections.IDictionary] -or !$sdkPin.Contains('sdk') -or $sdkPin.sdk -isnot [Collections.IDictionary] -or !$sdkPin.sdk.Contains('version') -or !$sdkPin.sdk.Contains('rollForward') -or $sdkPin.sdk.version -cne $runtimePolicy.sdkVersion -or $sdkPin.sdk.rollForward -cne $runtimePolicy.sdkRollForward) { throw 'sdk_release_policy_mismatch' }
    $runtimeConfigs = @{}
    foreach ($product in @('BeamKeep.App', 'BeamKeep.Host')) {
        $configPath = Join-Path $package ($product + '.runtimeconfig.json')
        if (!(Test-Path -LiteralPath $configPath -PathType Leaf)) { throw 'shipped_runtime_config_missing' }
        $config = Read-Json $configPath
        $runtimeConfigs[$product] = $config
        if ($config -is [Collections.IDictionary] -and $config.Contains('runtimeOptions') -and $config.runtimeOptions -is [Collections.IDictionary] -and $config.runtimeOptions.Contains('includedFrameworks')) { $artifactFacts.shippedFrameworks[$product] = $config.runtimeOptions.includedFrameworks }
    }
    foreach ($product in @('BeamKeep.App', 'BeamKeep.Host')) {
        $expected = if ($product -ceq 'BeamKeep.App') { @('Microsoft.NETCore.App', 'Microsoft.WindowsDesktop.App') } else { @('Microsoft.NETCore.App') }
        Assert-ShippedFrameworks $runtimeConfigs[$product] $expected
    }
    Add-Check 'shipped-runtime-policy' 'pass' 'shipped_framework_versions_verified' "The app and host self-contained runtimeconfigs declare exactly the required .NET $($runtimePolicy.frameworkVersion) frameworks, with SDK $($runtimePolicy.sdkVersion) pinned and rollForward disabled." @{ policy = $runtimePolicy; shippedFrameworks = $artifactFacts.shippedFrameworks }
} catch {
    $status = if ($_.Exception.Message -in @('verified_package_required', 'sdk_policy_unavailable', 'shipped_runtime_config_missing', 'self_contained_runtime_evidence_missing')) { 'unqualified' } else { 'failed' }
    Add-Check 'shipped-runtime-policy' $status $_.Exception.Message 'Shipped runtime versions must satisfy the explicit servicing policy; installing a newer SDK alone does not qualify the package.' @{ policy = $runtimePolicy; shippedFrameworks = $artifactFacts.shippedFrameworks }
}
try {
    $installer = Assert-WorkspacePath $InstallerPath
    if (!(Test-Path -LiteralPath $installer -PathType Leaf)) { throw 'installer_missing' }
    Assert-PeFile $installer
    $binding.installerSha256 = Get-Sha256 $installer
    $artifactFacts.installerPath = [IO.Path]::GetRelativePath($workspace, $installer)
    Add-Check 'installer-fingerprint' 'pass' 'installer_bytes_fingerprinted' 'The Windows installer exists and its exact SHA-256 was recorded. Embedded payload, installation and distribution are separate qualifications.'
} catch {
    $status = if ($_.Exception.Message -eq 'installer_missing') { 'unqualified' } else { 'failed' }
    Add-Check 'installer-fingerprint' $status $_.Exception.Message 'The installer could not be fingerprinted as a Windows executable.'
}
try {
    if (!$packageVerified) { throw 'verified_package_required' }
    $originsPath = Join-Path $package 'allowed-origins.json'
    if (!(Test-Path -LiteralPath $originsPath -PathType Leaf)) { throw 'native_origin_file_missing' }
    $origins = Read-Json $originsPath
    if ($origins -isnot [array] -or !$origins.Count) { throw 'invalid_native_origins' }
    $seen = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($origin in $origins) {
        if ($origin -isnot [string] -or $origin -cnotmatch '^chrome-extension://([a-p]{32})/$' -or !$seen.Add($origin)) { throw 'invalid_or_wildcard_origin' }
        $originIds += $Matches[1]
    }
    $devPath = Join-Path $workspace 'extension\DEV_EXTENSION_ID.txt'
    if (!(Test-Path -LiteralPath $devPath -PathType Leaf)) { throw 'development_identity_unavailable' }
    $devId = [IO.File]::ReadAllText((Assert-WorkspacePath $devPath)).Trim()
    if ($devId -cnotmatch '^[a-p]{32}$') { throw 'invalid_development_identity' }
    if ($extension -and $extension.Contains('key') -and (Get-ExtensionIdFromKey $extension.key) -cnotin $originIds) { throw 'manifest_key_origin_mismatch' }
    $artifactFacts.developmentExtensionId = $devId
    $artifactFacts.nativeOrigins = @($origins)
    $artifactFacts.originKind = if ($devId -cin $originIds) { 'development' } else { 'unapproved-production-candidate' }
    Add-Check 'native-origin-policy' 'pass' 'explicit_origins_only' 'Native origins are exact Chromium extension identities. Development and store-approved identities are evaluated separately.' @{ originKind = $artifactFacts.originKind; originCount = $origins.Count }
} catch {
    $status = if ($_.Exception.Message -in @('verified_package_required', 'native_origin_file_missing', 'development_identity_unavailable')) { 'unqualified' } else { 'failed' }
    Add-Check 'native-origin-policy' $status $_.Exception.Message 'The native origin policy could not establish valid exact extension identities.'
}

foreach ($target in @(@{ name = 'installer'; path = $installer }, @{ name = 'desktop-app'; path = $(if ($package) { Join-Path $package 'BeamKeep.App.exe' }) }, @{ name = 'native-host'; path = $(if ($package) { Join-Path $package 'BeamKeep.Host.exe' }) })) {
    $fact = [ordered]@{ artifact = $target.name; status = 'Unavailable'; signerThumbprint = $null; timestampThumbprint = $null }
    try {
        if (!$target.path -or !(Test-Path -LiteralPath $target.path -PathType Leaf)) { throw 'signature_artifact_missing' }
        $signature = Get-AuthenticodeSignature -LiteralPath (Assert-WorkspacePath $target.path)
        $fact.status = $signature.Status.ToString()
        if ($signature.SignerCertificate) { $fact.signerThumbprint = $signature.SignerCertificate.Thumbprint }
        if ($signature.TimeStamperCertificate) { $fact.timestampThumbprint = $signature.TimeStamperCertificate.Thumbprint }
    } catch { $fact.status = 'Unavailable' }
    $artifactFacts.signatures += $fact
}
$signatureStatus = if (@($artifactFacts.signatures | Where-Object { $_.status -notin @('Valid', 'Unavailable') }).Count) { 'failed' } elseif (@($artifactFacts.signatures | Where-Object { $_.status -eq 'Unavailable' -or !$_.timestampThumbprint }).Count) { 'unqualified' } else { 'pass' }
$signatureCode = if ($signatureStatus -eq 'failed') { 'authenticode_not_valid' } elseif ($signatureStatus -eq 'unqualified') { 'signature_or_timestamp_unavailable' } else { 'valid_timestamped_signatures' }
Add-Check 'signed-artifacts' $signatureStatus $signatureCode 'RC and production require Valid Authenticode signatures with timestamps on installer, desktop app and native host.' $artifactFacts.signatures

try {
    $evidenceFile = Assert-WorkspacePath $EvidencePath
    if (!$NoReport -and $evidenceFile.Equals($outputPath, [StringComparison]::OrdinalIgnoreCase)) { $reportWriteAllowed = $false; throw 'evidence_report_path_conflict' }
    if (!(Test-Path -LiteralPath $evidenceFile -PathType Leaf)) { throw 'evidence_document_missing' }
    $evidenceHash = Get-Sha256 $evidenceFile
    $evidence = Read-Json $evidenceFile
    Assert-Fields $evidence @('schemaVersion', 'artifactBinding', 'productionExtensionIds', 'qualifications')
    if (($evidence.schemaVersion -isnot [long] -and $evidence.schemaVersion -isnot [int]) -or $evidence.schemaVersion -ne 1 -or $evidence.qualifications -isnot [array] -or $evidence.productionExtensionIds -isnot [Collections.IDictionary]) { throw 'invalid_evidence_schema' }
    Assert-Binding $evidence.artifactBinding $binding
    foreach ($browser in $evidence.productionExtensionIds.Keys) {
        if ($browser -cnotin @('chrome', 'edge') -or $evidence.productionExtensionIds[$browser] -isnot [string] -or $evidence.productionExtensionIds[$browser] -cnotmatch '^[a-p]{32}$') { throw 'invalid_production_identity' }
        $productionIds[$browser] = $evidence.productionExtensionIds[$browser]
    }
    $ids = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($record in $evidence.qualifications) {
        if ($record -isnot [Collections.IDictionary] -or !$record.Contains('id') -or $record.id -cnotin $requirements.Keys -or !$ids.Add($record.id)) { throw 'duplicate_or_unknown_qualification' }
    }
    if ((Get-Sha256 $evidenceFile) -cne $evidenceHash) { throw 'evidence_changed_during_verification' }
    Add-Check 'evidence-document' 'pass' 'bound_evidence_document' 'The evidence document binds to the exact inspected artifact hashes.' @{ sha256 = $evidenceHash; recordCount = $evidence.qualifications.Count }
} catch {
    $code = $_.Exception.Message
    $status = if ($code -eq 'evidence_document_missing') { 'unqualified' } else { 'failed' }
    $evidence = $null; $productionIds = @{}
    Add-Check 'evidence-document' $status $code 'A valid artifact-bound qualification document is unavailable.'
}
$artifactFacts.productionExtensionIds = $productionIds
foreach ($id in $requirements.Keys) {
    $record = @()
    if ($evidence) { $record = @($evidence.qualifications | Where-Object { $_.id -ceq $id }) }
    if (!$record.Count) { Add-Check $id 'unqualified' 'qualification_missing' 'Required qualification has no accepted evidence.'; continue }
    try {
        $status = Assert-Record $record[0] $id $evidence.artifactBinding $binding $originIds $productionIds
        $code = if ($status -eq 'pass') { 'reviewed_evidence_accepted' } elseif ($status -eq 'failed') { 'documented_qualification_failure' } else { 'qualification_unavailable' }
        $summary = if ($status -eq 'unqualified') { 'The record explicitly withholds qualification; no passing evidence was accepted.' } else { 'Qualification status comes from a reviewed, artifact-bound record with complete case evidence and verified proof hashes.' }
        Add-Check $id $status $code $summary
    } catch { Add-Check $id 'unqualified' $_.Exception.Message 'Qualification evidence was rejected; this is an evidence gap, not a claimed test failure.' }
}
if (!$productionIds.Contains('chrome') -or !$productionIds.Contains('edge')) {
    Add-Check 'production-native-origins' 'unqualified' 'published_identities_missing' 'Chrome and Edge production identities must be supplied by real store approval evidence.'
} elseif ($artifactFacts.developmentExtensionId -cin $originIds) {
    Add-Check 'production-native-origins' 'failed' 'development_origin_in_production' 'The package still authorizes the development extension identity.'
} elseif ((Get-AggregateStatus @($checks | Where-Object { $_.id -in @('chrome-store-approval', 'edge-store-approval') } | ForEach-Object { $_.status })) -ne 'pass') {
    Add-Check 'production-native-origins' 'unqualified' 'store_approval_not_qualified' 'Declared production IDs have not passed both store approval gates.'
} else {
    $expectedIds = @($productionIds.Values | Sort-Object -Unique)
    if ($expectedIds.Count -ne $originIds.Count -or @($originIds | Where-Object { $_ -cnotin $expectedIds }).Count) {
        Add-Check 'production-native-origins' 'failed' 'production_origin_set_mismatch' 'The packaged origin set differs from the approved Chrome and Edge extension identities.'
    } else {
        $artifactFacts.originKind = 'store-approved-production'
        Add-Check 'production-native-origins' 'pass' 'approved_origin_set' 'Only store-approved Chrome and Edge identities are authorized by the package.'
    }
}
# A report must not silently bind evidence to bytes that changed during inspection.
try {
    if ($packageVerified) {
        foreach ($relative in $verifiedHashes.Keys) {
            $path = Assert-WorkspacePath (Join-Path $package $relative)
            if ((Get-Sha256 $path) -ine $verifiedHashes[$relative]) { throw 'artifact_changed_during_verification' }
        }
        $finalItems = @(Get-ChildItem -LiteralPath $package -Recurse -Force)
        if (@($finalItems | Where-Object { ($_.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0 }).Count) { throw 'artifact_changed_during_verification' }
        $finalFiles = @($finalItems | Where-Object { !$_.PSIsContainer -and $_.FullName -ine (Join-Path $package 'SHA256SUMS.json') })
        if ($finalFiles.Count -ne $verifiedHashes.Count) { throw 'artifact_changed_during_verification' }
        foreach ($file in $finalFiles) { if (!$verifiedHashes.ContainsKey([IO.Path]::GetRelativePath($package, $file.FullName))) { throw 'artifact_changed_during_verification' } }
    }
    if ($binding.packageInventorySha256 -and (Get-Sha256 (Join-Path $package 'SHA256SUMS.json')) -cne $binding.packageInventorySha256) { throw 'artifact_changed_during_verification' }
    if ($binding.installerSha256 -and (Get-Sha256 $installer) -cne $binding.installerSha256) { throw 'artifact_changed_during_verification' }
    if ($binding.extensionManifestSha256 -and (Get-Sha256 (Join-Path $package 'Extension\manifest.json')) -cne $binding.extensionManifestSha256) { throw 'artifact_changed_during_verification' }
    Add-Check 'artifact-stability' 'pass' 'fingerprints_stable' 'All verified payload hashes, the exact inventory, installer and extension-manifest fingerprints remained unchanged during inspection.'
} catch { Add-Check 'artifact-stability' 'failed' 'artifact_changed_during_verification' 'Artifact bytes changed or became unavailable during inspection.' }

if ($evidence) {
    $evidenceCheck = $checks | Where-Object { $_.id -ceq 'evidence-document' }
    try {
        if ((Get-Sha256 $evidenceFile) -cne $evidenceHash) { throw 'evidence_changed_during_verification' }
        foreach ($record in $evidence.qualifications) {
            $qualificationCheck = $checks | Where-Object { $_.id -ceq $record.id }
            if ($qualificationCheck.status -notin @('pass', 'failed')) { continue }
            foreach ($file in $record.files) {
                $proofPath = Assert-WorkspacePath (Join-Path $workspace (Assert-RelativePath $file.path))
                if ((Get-Sha256 $proofPath) -cne $file.sha256) { throw 'proof_changed_during_verification' }
            }
        }
    } catch {
        $evidenceCheck.status = 'failed'
        $evidenceCheck.reasonCode = 'evidence_or_proof_changed_during_verification'
        $evidenceCheck.summary = 'Evidence or an accepted proof changed or became unavailable during inspection; all later stages are blocked.'
    }
}

$baseGates = @('package-integrity', 'build-output-inventory', 'shipped-runtime-policy', 'installer-fingerprint', 'native-origin-policy', 'artifact-stability')
$matrix = [ordered]@{ alpha = $baseGates; 'private-beta' = $baseGates + @('evidence-document') + $betaEvidence; rc = $baseGates + @('evidence-document') + $betaEvidence + $rcEvidence + @('signed-artifacts'); production = $baseGates + @('evidence-document') + $betaEvidence + $rcEvidence + @('signed-artifacts', 'production-native-origins') + $productionEvidence }
$stageResults = [ordered]@{}
foreach ($name in $stages) {
    $required = @($matrix[$name])
    $stageChecks = @($checks | Where-Object { $_.id -cin $required })
    $status = Get-AggregateStatus @($stageChecks | ForEach-Object { $_.status })
    if ($stageChecks.Count -ne $required.Count) { $status = 'unqualified' }
    $stageResults[$name] = [ordered]@{ status = $status; qualified = ($status -eq 'pass'); requiredGates = $required; blockingGates = @($stageChecks | Where-Object { $_.status -ne 'pass' } | ForEach-Object { [ordered]@{ id = $_.id; status = $_.status; reasonCode = $_.reasonCode } }) }
}
$selected = $stageResults[$Stage]
$exitCode = if ($selected.status -eq 'pass') { 0 } elseif ($selected.status -eq 'unqualified') { 2 } else { 1 }
$report = [ordered]@{ schemaVersion = 1; generatedAtUtc = [DateTimeOffset]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ'); requestedStage = $Stage; status = $selected.status; qualified = $selected.qualified; exitCode = $exitCode; evaluationKind = 'artifact-inspection-and-reviewed-evidence'; artifactBinding = $binding; artifacts = $artifactFacts; stages = $stageResults; checks = @($checks); limitations = @('Alpha qualifies only the inspected on-disk build artifacts; source freshness and fresh build/test execution require separate evidence.', 'Hash verification establishes file integrity against the local inventory, not provenance or installer embedded-payload correspondence.', 'Reviewed qualification records are attestations: the verifier checks schema, case coverage and proof hashes but cannot authenticate a reviewer or independently reproduce browser, filesystem, privacy, accessibility, installer or store results.', 'No installer, browser, native host, signing, publishing, registry write, settings change or provider qualification was run by this verifier.') }
$json = ConvertTo-Json -InputObject $report -Depth 20
if ($reportWriteAllowed) {
    $reportPath = Assert-WorkspacePath $OutputPath
    $reportParent = [IO.Path]::GetDirectoryName($reportPath)
    $null = New-Item -ItemType Directory -Path $reportParent -Force
    $null = Assert-WorkspacePath $reportPath
    [IO.File]::WriteAllText($reportPath, $json + [Environment]::NewLine, [Text.UTF8Encoding]::new($false))
}
Write-Output $json
exit $exitCode
