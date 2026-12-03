param(
    [string]$PackageDirectory = '',
    [switch]$IncludeProtocolE2E
)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
$runFullE2E = $IncludeProtocolE2E.IsPresent -or [string]::IsNullOrWhiteSpace($PackageDirectory)
$stagedHostDir = $null

try {
    if ([string]::IsNullOrWhiteSpace($PackageDirectory)) {
        $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
        $env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
        $env:DOTNET_CLI_HOME = Join-Path $repoRoot '.cache\dotnet'
        $env:NUGET_PACKAGES = Join-Path $repoRoot '.cache\nuget'
        $dotnetExe = Join-Path $repoRoot '.tools\dotnet\dotnet.exe'
        $hostProj = Join-Path $repoRoot 'src\BeamKeep.Host\BeamKeep.Host.csproj'
        & $dotnetExe restore $hostProj -r win-x64 --locked-mode --nologo | Out-Null
        if ($LASTEXITCODE -ne 0) { throw 'Locked restore failed for BeamKeep.Host.' }
        & $dotnetExe build $hostProj -r win-x64 --no-restore --nologo -v q | Out-Null
        if ($LASTEXITCODE -ne 0) { throw 'Build failed for BeamKeep.Host.' }
        $buildOut = Join-Path $repoRoot 'src\BeamKeep.Host\bin\Debug\net10.0-windows\win-x64'
        $stagedHostDir = Join-Path $repoRoot ('artifacts\smoke-host-stage-' + [Guid]::NewGuid().ToString('N'))
        New-Item -ItemType Directory -Path $stagedHostDir -Force | Out-Null
        Copy-Item -Path (Join-Path $buildOut '*') -Destination $stagedHostDir -Recurse -Force
        $extId = (Get-Content -LiteralPath (Join-Path $repoRoot 'extension\DEV_EXTENSION_ID.txt') -Raw).Trim()
        $allowedJson = ConvertTo-Json -InputObject @("chrome-extension://$extId/") -Compress
        [IO.File]::WriteAllText((Join-Path $stagedHostDir 'allowed-origins.json'), $allowedJson, [Text.UTF8Encoding]::new($false))
        $PackageDirectory = $stagedHostDir
    }

    $origin = @(Get-Content -LiteralPath (Join-Path $PackageDirectory 'allowed-origins.json') -Raw | ConvertFrom-Json)[0]
    $hostExe = Join-Path $PackageDirectory 'BeamKeep.Host.exe'

    function Invoke-HostProbe([string]$Origin, [byte[]]$InputBytes, [string[]]$ExtraArgs = @(), [hashtable]$ExtraEnv = @{}) {
        $info = [Diagnostics.ProcessStartInfo]::new($hostExe)
        $info.UseShellExecute = $false
        $info.CreateNoWindow = $true
        $info.RedirectStandardInput = $true
        $info.RedirectStandardOutput = $true
        $info.RedirectStandardError = $true
        $info.ArgumentList.Add($Origin)
        foreach ($arg in $ExtraArgs) { $info.ArgumentList.Add($arg) }
        foreach ($kv in $ExtraEnv.GetEnumerator()) { $info.Environment[$kv.Key] = $kv.Value }
        $process = [Diagnostics.Process]::new()
        $process.StartInfo = $info
        try {
            if (!$process.Start()) { throw 'Host did not start.' }
            $output = [IO.MemoryStream]::new()
            try {
                $read = $process.StandardOutput.BaseStream.CopyToAsync($output)
                $errors = $process.StandardError.ReadToEndAsync()
                if ($InputBytes.Length -gt 0) {
                    $process.StandardInput.BaseStream.Write($InputBytes, 0, $InputBytes.Length)
                }
                $process.StandardInput.Close()
                if (!$process.WaitForExit(15000)) { $process.Kill(); throw 'Host smoke test timed out.' }
                $read.GetAwaiter().GetResult()
                return @{exitCode=$process.ExitCode;bytes=$output.ToArray();stderr=$errors.GetAwaiter().GetResult()}
            } finally { $output.Dispose() }
        } finally { $process.Dispose() }
    }

    function Send-NativeRequest([object]$Payload, [string[]]$ExtraArgs = @(), [hashtable]$ExtraEnv = @{}) {
        $json = $Payload | ConvertTo-Json -Compress -Depth 8
        $body = [Text.Encoding]::UTF8.GetBytes($json)
        $framed = [byte[]]([BitConverter]::GetBytes([uint32]$body.Length) + $body)
        $result = Invoke-HostProbe $origin $framed $ExtraArgs $ExtraEnv
        if ($result.exitCode -ne 0 -or $result.stderr.Length -ne 0 -or $result.bytes.Length -lt 4) {
            throw "Host call failed for $($Payload.operation): exit=$($result.exitCode), stderr=$($result.stderr)"
        }
        $length = [BitConverter]::ToUInt32($result.bytes, 0)
        if ($length -ne $result.bytes.Length - 4) { throw "Response framing mismatch for $($Payload.operation)." }
        return ([Text.Encoding]::UTF8.GetString($result.bytes, 4, $length) | ConvertFrom-Json)
    }

    $id = [Guid]::NewGuid().ToString()
    $response = Send-NativeRequest @{protocolVersion=1;requestId=$id;operation='handshake'}
    if ($response.status -ne 'ready' -or $response.requestId -ne $id -or $response.protocolVersion -ne 1) { throw 'Packaged handshake response mismatch.' }
    'PASS packaged native host handshake and clean binary stdout'

    $denied = Invoke-HostProbe 'chrome-extension://aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa/' ([byte[]]@())
    if ($denied.exitCode -ne 2 -or $denied.bytes.Length -ne 0 -or $denied.stderr.Length -ne 0) { throw 'Unapproved origin was not rejected cleanly.' }
    'PASS packaged native host rejects unapproved origin'

    $truncated = Invoke-HostProbe $origin ([byte[]]@(10,0,0,0,123))
    if ($truncated.exitCode -ne 0 -or $truncated.bytes.Length -ne 0 -or $truncated.stderr.Length -ne 0) { throw 'Truncated request emitted an unexpected response.' }
    'PASS packaged native host terminates cleanly on truncated request'

    if ($runFullE2E) {
        $e2eRoot = Join-Path ([IO.Path]::GetTempPath()) ('beamkeep-host-e2e-' + [Guid]::NewGuid().ToString('N'))
        $dataDir = Join-Path $e2eRoot 'state'
        $vault = Join-Path $e2eRoot 'vault'
        $juncTarget = Join-Path $e2eRoot 'junc-target'
        $juncDir = Join-Path $e2eRoot 'junc-state'
        New-Item -ItemType Directory -Path $dataDir, (Join-Path $vault 'NewNotes'), (Join-Path $vault 'ByPage'), (Join-Path $vault 'Existing'), $juncTarget -Force | Out-Null
        $null = & cmd.exe /c mklink /J "`"$juncDir`"" "`"$juncTarget`"" 2>&1
        try {
            $existingNote = Join-Path $vault 'Existing\Log.md'
            [IO.File]::WriteAllText($existingNote, "# Log`n", [Text.UTF8Encoding]::new($false))

            # Guarded data-dir validation refusals
            foreach ($badCase in @(
                @{ args = @('--data-dir=relative\path'); env = @{}; label = 'relative --data-dir' },
                @{ args = @('--data-dir=\\server\share\beamkeep'); env = @{}; label = 'UNC --data-dir' },
                @{ args = @("--data-dir=$juncDir"); env = @{}; label = 'junction --data-dir' },
                @{ args = @(); env = @{ BEAMKEEP_DATA_DIR = 'relative\env' }; label = 'relative BEAMKEEP_DATA_DIR' }
            )) {
                $badRes = Invoke-HostProbe $origin ([byte[]]@()) $badCase.args $badCase.env
                if ($badRes.exitCode -ne 2) { throw "Expected exit 2 for $($badCase.label), got $($badRes.exitCode)." }
            }
            'PASS native host refuses unsafe or non-canonical --data-dir and BEAMKEEP_DATA_DIR'

            # Seed isolated configuration using .NET 10 helper (pwsh runs on .NET 9 and cannot load .NET 10 DLLs directly)
            $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
            $env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
            $env:DOTNET_CLI_HOME = Join-Path $repoRoot '.cache\dotnet'
            $env:NUGET_PACKAGES = Join-Path $repoRoot '.cache\nuget'
            $dotnetExe = Join-Path $repoRoot '.tools\dotnet\dotnet.exe'
            $testProj = Join-Path $repoRoot 'tests\BeamKeep.Windows.Tests\BeamKeep.Windows.Tests.csproj'
            & $dotnetExe restore $testProj -r win-x64 --locked-mode --nologo | Out-Null
            if ($LASTEXITCODE -ne 0) { throw 'Locked restore failed for BeamKeep.Windows.Tests.' }
            & $dotnetExe run --project $testProj -r win-x64 --no-restore -- --seed-host-smoke $dataDir $vault | Out-Null
            if ($LASTEXITCODE -ne 0) { throw 'Failed to seed native host E2E configuration.' }

            $hostArgs = @("--data-dir=$dataDir")
            # 1. destinations
            $destResp = Send-NativeRequest @{protocolVersion=1;requestId=[Guid]::NewGuid().ToString();operation='destinations'} $hostArgs
            if ($destResp.status -ne 'ready' -or @($destResp.destinations).Count -ne 3) { throw 'destinations operation failed.' }
            'PASS native host destinations returns configured profiles'

            # 2. capture -> create (via rule)
            $opCreate = [Guid]::NewGuid().ToString()
            $capCreate = @{operationId=$opCreate;text='Create passage';pageUrl='https://create.example/p';frameUrl=$null;title='Create';capturedAt='2026-11-26T12:00:00Z'}
            $respCreate = Send-NativeRequest @{protocolVersion=1;requestId=[Guid]::NewGuid().ToString();operation='capture';capture=$capCreate} $hostArgs
            if ($respCreate.status -ne 'confirmed' -or $respCreate.destinationLabel -ne 'New Notes') { throw "create capture failed: $($respCreate | ConvertTo-Json -Compress)" }
            $createdNote = Join-Path $vault ("NewNotes\capture-" + $opCreate.Replace('-', '') + '.md')
            if (!(Test-Path -LiteralPath $createdNote -PathType Leaf)) { throw 'Created note missing on disk.' }
            'PASS native host stdio E2E create capture confirmed on disk'

            # 3. capture -> append (via rule, tested with BEAMKEEP_DATA_DIR)
            $opAppend = [Guid]::NewGuid().ToString()
            $capAppend = @{operationId=$opAppend;text='Append passage';pageUrl='https://append.example/p';frameUrl=$null;title='Append';capturedAt='2026-11-26T12:00:00Z'}
            $respAppend = Send-NativeRequest @{protocolVersion=1;requestId=[Guid]::NewGuid().ToString();operation='capture';capture=$capAppend} @() @{BEAMKEEP_DATA_DIR=$dataDir}
            if ($respAppend.status -ne 'confirmed' -or $respAppend.destinationLabel -ne 'By Page') { throw "append capture failed: $($respAppend | ConvertTo-Json -Compress)" }
            if (@(Get-ChildItem -LiteralPath (Join-Path $vault 'ByPage') -Filter 'source-v1-*.md').Count -ne 1) { throw 'Managed source note missing on disk.' }
            'PASS native host stdio E2E append capture confirmed via BEAMKEEP_DATA_DIR'

            # 4. capture -> needsDestination (unmatched URL, no default)
            $opChoice = [Guid]::NewGuid().ToString()
            $capChoice = @{operationId=$opChoice;text='Choice passage';pageUrl='https://unmatched.example/p';frameUrl=$null;title='Choice';capturedAt='2026-11-26T12:00:00Z'}
            $respChoice = Send-NativeRequest @{protocolVersion=1;requestId=[Guid]::NewGuid().ToString();operation='capture';capture=$capChoice} $hostArgs
            if ($respChoice.status -ne 'needsDestination' -or @($respChoice.destinations).Count -ne 3) { throw 'needsDestination response mismatch.' }
            'PASS native host stdio E2E needsDestination prompts without writing'

            # 5. capture -> append-existing (explicit destinationId)
            $respExisting = Send-NativeRequest @{protocolVersion=1;requestId=[Guid]::NewGuid().ToString();operation='capture';capture=$capChoice;destinationId='dest-existing'} $hostArgs
            if ($respExisting.status -ne 'confirmed' -or $respExisting.destinationLabel -ne 'Existing Log') { throw 'append-existing capture failed.' }
            if (([IO.File]::ReadAllText($existingNote)) -notmatch 'Choice passage') { throw 'Existing note did not receive appended passage.' }
            'PASS native host stdio E2E append-existing capture confirmed on disk'

            # 6. capture replay -> returns confirmed without destinationLabel and without duplicate write
            $beforeReplay = [IO.File]::ReadAllBytes($existingNote)
            $respReplay = Send-NativeRequest @{protocolVersion=1;requestId=[Guid]::NewGuid().ToString();operation='capture';capture=$capChoice;destinationId='dest-existing'} $hostArgs
            if ($respReplay.status -ne 'confirmed' -or $null -ne $respReplay.destinationLabel) { throw 'Replay response mismatch.' }
            if ([Convert]::ToBase64String([IO.File]::ReadAllBytes($existingNote)) -cne [Convert]::ToBase64String($beforeReplay)) { throw 'Replay modified existing note.' }
            'PASS native host stdio E2E replay returns receipt without rewriting'

            # 7. status confirmed & status unknown
            $respStatus = Send-NativeRequest @{protocolVersion=1;requestId=[Guid]::NewGuid().ToString();operation='status';operationId=$opCreate} $hostArgs
            if ($respStatus.status -ne 'confirmed' -or $respStatus.evidenceScope -ne 'localFilesystem') { throw 'Confirmed status lookup failed.' }
            $respMissing = Send-NativeRequest @{protocolVersion=1;requestId=[Guid]::NewGuid().ToString();operation='status';operationId=[Guid]::NewGuid().ToString()} $hostArgs
            if ($respMissing.status -ne 'unknown' -or $respMissing.errorCode -ne 'OPERATION_NOT_FOUND' -or $respMissing.evidenceScope -ne 'localFilesystem') { throw 'Missing status lookup failed.' }
            'PASS native host stdio E2E status returns localFilesystem receipts'
        } finally {
            if (Test-Path -LiteralPath $juncDir) { (Get-Item -LiteralPath $juncDir -Force).Delete() }
            if (Test-Path -LiteralPath $e2eRoot) { Remove-Item -LiteralPath $e2eRoot -Recurse -Force -ErrorAction SilentlyContinue }
        }
    }
    'Process-level smoke only; browser and note-delivery integration remain separate tests.'
} finally {
    if ($stagedHostDir -and (Test-Path -LiteralPath $stagedHostDir)) {
        Remove-Item -LiteralPath $stagedHostDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}
