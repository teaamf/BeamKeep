param([string]$PackageDirectory = (Join-Path (Split-Path $PSScriptRoot) 'artifacts\package\BeamKeep'))
$ErrorActionPreference = 'Stop'
$origin = @(Get-Content -LiteralPath (Join-Path $PackageDirectory 'allowed-origins.json') -Raw | ConvertFrom-Json)[0]
function Invoke-HostProbe([string]$Origin, [byte[]]$InputBytes) {
    $info = [Diagnostics.ProcessStartInfo]::new((Join-Path $PackageDirectory 'BeamKeep.Host.exe'))
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.RedirectStandardInput = $true
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    $info.ArgumentList.Add($Origin)
    $process = [Diagnostics.Process]::new()
    $process.StartInfo = $info
    try {
        if (!$process.Start()) { throw 'Host did not start.' }
        $output = [IO.MemoryStream]::new()
        try {
            $read = $process.StandardOutput.BaseStream.CopyToAsync($output)
            $errors = $process.StandardError.ReadToEndAsync()
            $process.StandardInput.BaseStream.Write($InputBytes)
            $process.StandardInput.Close()
            if (!$process.WaitForExit(10000)) { $process.Kill(); throw 'Host smoke test timed out.' }
            $read.GetAwaiter().GetResult()
            return @{exitCode=$process.ExitCode;bytes=$output.ToArray();stderr=$errors.GetAwaiter().GetResult()}
        } finally { $output.Dispose() }
    } finally { $process.Dispose() }
}
$id = [Guid]::NewGuid().ToString()
$body = [Text.Encoding]::UTF8.GetBytes((@{protocolVersion=1;requestId=$id;operation='handshake'} | ConvertTo-Json -Compress))
$framed = [byte[]]([BitConverter]::GetBytes([uint32]$body.Length) + $body)
$result = Invoke-HostProbe $origin $framed
if ($result.exitCode -ne 0 -or $result.stderr.Length -ne 0 -or $result.bytes.Length -lt 4) { throw 'Packaged handshake failed.' }
$length = [BitConverter]::ToUInt32($result.bytes,0)
if ($length -ne $result.bytes.Length-4) { throw 'Packaged response framing mismatch.' }
$response = [Text.Encoding]::UTF8.GetString($result.bytes,4,$length) | ConvertFrom-Json
if ($response.status -ne 'ready' -or $response.requestId -ne $id -or $response.protocolVersion -ne 1) { throw 'Packaged handshake response mismatch.' }
'PASS packaged native host handshake and clean binary stdout'
$denied = Invoke-HostProbe 'chrome-extension://aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa/' ([byte[]]@())
if ($denied.exitCode -ne 2 -or $denied.bytes.Length -ne 0 -or $denied.stderr.Length -ne 0) { throw 'Unapproved origin was not rejected cleanly.' }
'PASS packaged native host rejects unapproved origin'
$truncated = Invoke-HostProbe $origin ([byte[]]@(10,0,0,0,123))
if ($truncated.exitCode -ne 0 -or $truncated.bytes.Length -ne 0 -or $truncated.stderr.Length -ne 0) { throw 'Truncated request emitted an unexpected response.' }
'PASS packaged native host terminates cleanly on truncated request'
'Process-level smoke only; browser and note-delivery integration remain separate tests.'
