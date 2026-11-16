$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:DOTNET_CLI_HOME = Join-Path $PSScriptRoot '.cache\dotnet'
$env:NUGET_PACKAGES = Join-Path $PSScriptRoot '.cache\nuget'
$dotnetExe = Join-Path $PSScriptRoot '.tools\dotnet\dotnet.exe'
foreach ($project in @('tests\BeamKeep.Core.Tests\BeamKeep.Core.Tests.csproj','tests\BeamKeep.Windows.Tests\BeamKeep.Windows.Tests.csproj')) {
    if (!(Test-Path $project)) { throw "Required test project missing: $project" }
    & {
        & $dotnetExe restore $project -r win-x64 --locked-mode --nologo
        if ($LASTEXITCODE -ne 0) { throw "Locked test restore failed: $project" }
        & $dotnetExe run --project $project --no-restore
        if ($LASTEXITCODE -ne 0) { throw "Tests failed: $project" }
    }
}
if (!(Test-Path 'extension\package.json')) { throw 'Required extension package missing.' }
& {
    Push-Location extension
    try { & npm.cmd test; if ($LASTEXITCODE -ne 0) { throw 'Browser unit tests failed' } } finally { Pop-Location }
}
& (Join-Path $PSScriptRoot 'scripts\check-ledger.ps1')
& (Join-Path $PSScriptRoot 'scripts\check-error-inventory.ps1')
# Release tooling needs PowerShell 7; it runs after every application suite.
& (Join-Path $PSScriptRoot 'scripts\smoke-release-promotion.ps1')
