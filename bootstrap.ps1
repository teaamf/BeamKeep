param([switch]$Force)
$ErrorActionPreference = 'Stop'
$sdkVersion = '10.0.401'
$sdkHash = '24b670ad3d923bfcf47df6c3b034152398b42f6dbc388e10d783aee1cfb5e5817d399fc0ae2a12cfa822a55e61d34830ccb15c50ef6efee437ab874bb7c79430'
$sdkRoot = Join-Path $PSScriptRoot '.tools\dotnet'
$sdkZip = Join-Path $PSScriptRoot ".tools\dotnet-sdk-$sdkVersion-win-x64.zip"
if ($PSVersionTable.PSVersion.Major -lt 7 -and !(Get-Command pwsh -ErrorAction SilentlyContinue)) {
  Write-Warning 'PowerShell 7 was not found. build.ps1 and the application suites run on Windows PowerShell 5.1; packaging, release verification and the final release-promotion check in test.ps1 require PowerShell 7.'
}
if ((Test-Path (Join-Path $sdkRoot "sdk\$sdkVersion")) -and !$Force) { Write-Output "SDK $sdkVersion is available."; exit 0 }
New-Item -ItemType Directory -Path $sdkRoot -Force | Out-Null
if (!(Test-Path $sdkZip)) {
  Invoke-WebRequest -Uri "https://builds.dotnet.microsoft.com/dotnet/Sdk/$sdkVersion/dotnet-sdk-$sdkVersion-win-x64.zip" -OutFile $sdkZip
}
if ((Get-FileHash -LiteralPath $sdkZip -Algorithm SHA512).Hash.ToLowerInvariant() -ne $sdkHash) { throw 'SDK archive integrity verification failed.' }
Expand-Archive -LiteralPath $sdkZip -DestinationPath $sdkRoot -Force
& (Join-Path $sdkRoot 'dotnet.exe') --version
if ($LASTEXITCODE -ne 0) { throw 'SDK verification failed.' }
