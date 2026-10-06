$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$version = '152.0.7977.82'
$directory = Join-Path $root '.tools\chrome'
$archive = Join-Path $root '.tools\chrome-152.0.7977.82-win64.zip'
$executable = Join-Path $directory 'chrome-win64\chrome.exe'
$url = "https://storage.googleapis.com/chrome-for-testing-public/$version/win64/chrome-win64.zip"
# Test-only upstream artifact. CfT Windows binaries can be unsigned (upstream issue 175).
# Verify archive provenance over HTTPS before extraction; MD5 here is transport integrity,
# not a substitute for product release signing.
if (!(Test-Path $archive)) { Invoke-WebRequest -Uri $url -OutFile $archive }
$headers = (Invoke-WebRequest -Uri $url -Method Head).Headers
$hashHeader = $headers['x-goog-hash'] -join ','
if ($hashHeader -notmatch 'md5=([A-Za-z0-9+/=]+)') { throw 'Official archive checksum unavailable.' }
$expected = [Convert]::ToHexString([Convert]::FromBase64String($Matches[1]))
if ((Get-FileHash -LiteralPath $archive -Algorithm MD5).Hash -ne $expected) { throw 'Official archive checksum mismatch.' }
if (!(Test-Path $executable)) {
    New-Item -ItemType Directory -Path $directory -Force | Out-Null
    if (!(Test-Path $archive)) { Invoke-WebRequest -Uri "https://storage.googleapis.com/chrome-for-testing-public/$version/win64/chrome-win64.zip" -OutFile $archive }
    Expand-Archive -LiteralPath $archive -DestinationPath $directory -Force
}
$signature = Get-AuthenticodeSignature -LiteralPath $executable
if ($signature.Status -notin @('Valid','NotSigned')) { throw 'Unexpected test browser signature status.' }
[pscustomobject]@{version=$version;source=$url;archiveMd5=$expected;archiveSha256=(Get-FileHash $archive -Algorithm SHA256).Hash;testOnly=$true;signature=$signature.Status.ToString();sha256=(Get-FileHash $executable -Algorithm SHA256).Hash} | ConvertTo-Json
