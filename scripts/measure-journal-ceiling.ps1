#Requires -Version 7.0
# Measures the sealed-journal reader at a given size (compaction design sections 5 and 5a).
# It fills a NEW journal under artifacts\journal-ceiling with completed records, compacts them,
# then times cold processes for Status, replayed Begin, a not-found Status and a new Begin.
# It never reads or writes %LOCALAPPDATA%\BeamKeep. Output is JSON lines; record it in STATUS.
param([ValidateRange(1, 249999)][int]$Records = 249000)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath (Split-Path $PSScriptRoot -Parent)
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_CLI_HOME = Join-Path $PWD '.cache\dotnet'
$env:NUGET_PACKAGES = Join-Path $PWD '.cache\nuget'
$dotnetExe = Join-Path $PWD '.tools\dotnet\dotnet.exe'
$project = 'tests\BeamKeep.Windows.Tests\BeamKeep.Windows.Tests.csproj'
& $dotnetExe restore $project -r win-x64 --locked-mode --nologo
if ($LASTEXITCODE -ne 0) { throw 'Locked restore failed.' }
& $dotnetExe build $project -c Release -r win-x64 --no-restore --nologo
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
$exe = Join-Path $PWD 'tests\BeamKeep.Windows.Tests\bin\Release\net10.0-windows\win-x64\BeamKeep.Windows.Tests.exe'
if (!(Test-Path -LiteralPath $exe -PathType Leaf)) { throw "Benchmark host not found: $exe" }
$data = Join-Path $PWD ('artifacts\journal-ceiling\' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path (Split-Path $data -Parent) -Force | Out-Null
& $exe --journal-ceiling-benchmark $data $Records
if ($LASTEXITCODE -ne 0) { throw 'Benchmark failed.' }
Write-Output "Benchmark journal kept at $data; delete it when the numbers are recorded."
