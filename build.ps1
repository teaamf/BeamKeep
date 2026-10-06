param([string]$Configuration = 'Debug')
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:DOTNET_CLI_HOME = Join-Path $PSScriptRoot '.cache\dotnet'
$env:NUGET_PACKAGES = Join-Path $PSScriptRoot '.cache\nuget'
$dotnetExe = Join-Path $PSScriptRoot '.tools\dotnet\dotnet.exe'
if (!(Test-Path $dotnetExe)) { throw 'Run bootstrap.ps1 first.' }
foreach ($project in @('src\BeamKeep.Host\BeamKeep.Host.csproj', 'src\BeamKeep.App\BeamKeep.App.csproj')) {
  if (!(Test-Path $project)) { throw "Required project missing: $project" }
  & {
    & $dotnetExe restore $project -r win-x64 --locked-mode --nologo
    if ($LASTEXITCODE -ne 0) { throw "Locked restore failed: $project" }
    & $dotnetExe build $project -c $Configuration --no-restore --nologo
    if ($LASTEXITCODE -ne 0) { throw "Build failed: $project" }
  }
}
if (!(Test-Path 'extension\package-lock.json')) { throw 'Required extension lockfile missing.' }
& {
  Push-Location extension
  try { & npm.cmd ci; if ($LASTEXITCODE -ne 0) { throw 'npm restore failed' }; & npm.cmd run build; if ($LASTEXITCODE -ne 0) { throw 'Extension build failed' } } finally { Pop-Location }
}

