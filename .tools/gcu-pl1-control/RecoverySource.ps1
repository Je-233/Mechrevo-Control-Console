#Requires -Version 7.5
. (Join-Path $PSScriptRoot 'ProfileSnapshot.ps1')
. (Join-Path $PSScriptRoot 'OfflineFlow.ps1')
$script:GcuRecoverySourceWorkspace=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))

function Get-GcuRecoverySourcePaths {
    param([ValidateSet('6eba6d12-7037-4f37-b131-64d72b4d8ccc','077ce1b9-3a45-41c6-ab57-8522815742b7')]
        [string]$SourceRunId='6eba6d12-7037-4f37-b131-64d72b4d8ccc')
    $runN=([Guid]$SourceRunId).ToString('N')
    $result=".tools/gcu-pl1-control/results/$runN"
    $package=".tools/gcu-pl1-control/packages/$runN"
    $captureN=if($runN -ceq '077ce1b93a4541c6ab578522815742b7'){'9f2db202161d410695c7219e38a231e8'}else{'9f7f42f797364b21a619c7426fe8d916'}
    $cpu=".tools/blender/results/blender-cpu-stage-$captureN"
    foreach($name in @('000001-Baseline-0001-mainOption.bin','000001-Baseline-0001-profile.bin','000001-Baseline.json',
        '000002-BeforeApply.json','000003-Applied-0002-mainOption.bin','000003-Applied-0002-profile.bin','000003-Applied.json',
        '000004-BeforeRestore.json','000005-Protocol.json','000006-Finished.json','completion.json','cpu-diagnostic.json',
        'cpu-request.json','cpu-stderr.log','cpu-stdout.log','cpu-worker-result.json','cpu-worker-started.once','started.once')){"$result/$name"}
    foreach($name in @('launch-completion.json','launch.once','package.json')){"$package/$name"}
    foreach($name in @('blender-open-data-capture.log','blender-open-data-manifest.json','preparation/blender_download.stderr.txt',
        'preparation/blender_download.stdout.txt','preparation/scenes_download.stderr.txt','preparation/scenes_download.stdout.txt')){"$cpu/$name"}
    if($runN -ceq '077ce1b93a4541c6ab578522815742b7'){
        "$cpu/suites/warmup/01/stdout.json"
        "$cpu/suites/warmup/01/stderr.txt"
    }
}

function ConvertTo-GcuVerifiedRecoverySource {
    [CmdletBinding()]
    param([Parameter(Mandatory)][Collections.IDictionary]$BytesByPath,[Parameter(Mandatory)][string]$WorkspaceRoot,
        [string]$SourceRunId='6eba6d12-7037-4f37-b131-64d72b4d8ccc')
    $paths=@(Get-GcuRecoverySourcePaths -SourceRunId $SourceRunId)
    $run=([Guid]$SourceRunId).ToString('D')
    $is077=$run -ceq '077ce1b9-3a45-41c6-ab57-8522815742b7'
    $capture=if($is077){'9f2db202-161d-4106-95c7-219e38a231e8'}else{'9f7f42f7-9736-4b21-a619-c7426fe8d916'}
    $packageHash=if($is077){'28C95795B5EB853877508DF7745BBE33F9D33E818A577F7400B4938593BEA288'}else{'AF0848FFD51CD3C6FB4E5507D74D5C1F7F32FFE5A0BD8D6070261BAFBBE1389B'}
    $result='.tools/gcu-pl1-control/results/'+$run.Replace('-','')
    $package='.tools/gcu-pl1-control/packages/'+$run.Replace('-','')
    $cpu='.tools/blender/results/blender-cpu-stage-'+$capture.Replace('-','')
    $hashes=@{}
    foreach($path in $paths){
        if(-not $BytesByPath.Contains($path) -or $BytesByPath[$path] -isnot [byte[]]){throw 'recovery_source:missing_file'}
        $hashes[$path]=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($BytesByPath[$path]))
    }
    if($BytesByPath.Count -ne $paths.Count){throw 'recovery_source:file_list'}
    if($hashes["$package/package.json"] -cne $packageHash){throw 'recovery_source:package_digest'}
    function Read-SourceJson([string]$Path){
        $text=[Text.UTF8Encoding]::new($false,$true).GetString($BytesByPath[$Path]).TrimStart([char]0xFEFF)
        ConvertFrom-Json -InputObject $text -AsHashtable -DateKind String -Depth 100 -ErrorAction Stop
    }
    function Test-SourceValue($Left,$Right){
        [Text.Json.Nodes.JsonNode]::DeepEquals(
            [Text.Json.Nodes.JsonNode]::Parse((ConvertTo-Json -InputObject $Left -Depth 100 -Compress)),
            [Text.Json.Nodes.JsonNode]::Parse((ConvertTo-Json -InputObject $Right -Depth 100 -Compress)))
    }
    $oldPackage=Read-SourceJson "$package/package.json"
    $launch=Read-SourceJson "$package/launch-completion.json"
    $launchedAt=[DateTimeOffset]::MinValue
    if($oldPackage.packageId -cne $run -or $oldPackage.schemaVersion -ne 2 -or $oldPackage.inputKind -cne 'field_diagnostic' -or
        $oldPackage.scope.kind -cne 'cpu_gaming75_4w3s' -or $launch.packageId -cne $run -or $launch.status -cne 'failed' -or
        -not [DateTimeOffset]::TryParse([Text.Encoding]::UTF8.GetString($BytesByPath["$package/launch.once"]).Trim(),[ref]$launchedAt) -or
        -not [StringComparer]::OrdinalIgnoreCase.Equals($launch.runPath,[IO.Path]::GetFullPath((Join-Path $WorkspaceRoot $result)))){throw 'recovery_source:launch_binding'}
    if([Text.Encoding]::UTF8.GetString($BytesByPath["$result/started.once"]).Trim() -cne $run){throw 'recovery_source:run_identity'}
    $diagnostic=Read-SourceJson "$result/cpu-diagnostic.json"
    $controlPaths=@($paths|Where-Object {$_ -clike "$result/*" -and [IO.Path]::GetFileName($_) -cnotin @('cpu-diagnostic.json','cpu-worker-started.once','cpu-stdout.log','cpu-stderr.log')})
    $seen=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach($file in $diagnostic.files){
        $path=([string]$file.path).Replace('\','/')
        if($path -cnotin $controlPaths -or -not $seen.Add($path)){throw 'recovery_source:diagnostic_file_list'}
    }
    if($seen.Count -ne $controlPaths.Count){throw 'recovery_source:diagnostic_file_list'}
    foreach($file in $diagnostic.files){
        if($file.sha256 -cne $hashes[$file.path.Replace('\','/')]){throw 'recovery_source:diagnostic_file_digest'}
    }
    $records=@{}
    foreach($pair in @(@('000001-Baseline.json','Baseline'),@('000002-BeforeApply.json','BeforeApply'),@('000003-Applied.json','Applied'),
        @('000004-BeforeRestore.json','BeforeRestore'),@('000005-Protocol.json','Protocol'),@('000006-Finished.json','Finished'),@('completion.json','Finished'))){
        $record=Read-SourceJson "$result/$($pair[0])"
        if($record.runId -cne $run -or $record.stage -cne $pair[1]){throw 'recovery_source:run_identity'}
        $records[$pair[0]]=$record
    }
    $completed=$records['completion.json'].value
    if(-not (Test-SourceValue $completed $records['000006-Finished.json'].value)){throw 'recovery_source:completion_binding'}
    if($completed.observations -isnot [Collections.IDictionary] -or $completed.observations.Count -ne 3 -or
        @($completed.observations.Keys|Where-Object {$_ -cnotin @('Baseline','Applied','BeforeRestore')}).Count -ne 0 -or
        -not (Test-SourceValue $completed.observations.BeforeRestore $records['000004-BeforeRestore.json'].value)){throw 'recovery_source:completion_binding'}
    if($completed.inputKind -cne 'field_diagnostic' -or $completed.status -cne 'failed' -or $completed.recovery -cne 'unconfirmed' -or
        $completed.applyAttempted -isnot [bool] -or -not $completed.applyAttempted -or
        $completed.restoreAttempted -isnot [bool] -or $completed.restoreAttempted -or
        $records['000002-BeforeApply.json'].value.PL1 -cne '75'){throw 'recovery_source:completion_state'}
    foreach($flag in @('evidenceComplete','closed')){
        if($completed.$flag -isnot [bool] -or -not $completed.$flag){throw 'recovery_source:completion_state'}
    }
    foreach($flag in @('started','settled','cleanupConfirmed')){
        if($completed.work.$flag -isnot [bool] -or -not $completed.work.$flag){throw 'recovery_source:completion_state'}
    }
    $request=Read-SourceJson "$result/cpu-request.json"
    $worker=Read-SourceJson "$result/cpu-worker-result.json"
    $workerStarted=Read-SourceJson "$result/cpu-worker-started.once"
    foreach($value in @($diagnostic,$request,$worker,$workerStarted)){
        if($value.schemaVersion -ne 1 -or $value.runId -cne $run -or $value.captureId -cne $capture){throw 'recovery_source:cpu_identity'}
    }
    foreach($value in @($diagnostic,$request,$worker)){
        if($value.inputKind -cne 'field_diagnostic' -or $value.packageSha256 -cne $packageHash){throw 'recovery_source:cpu_identity'}
    }
    if($diagnostic.kind -cne 'gcu_cpu_diagnostic'){throw 'recovery_source:cpu_identity'}
    foreach($flag in @('status','recovery','closed','evidenceComplete')){
        if(-not (Test-SourceValue $diagnostic.$flag $completed.$flag)){throw 'recovery_source:completion_state'}
    }
    if(([string]$request.appliedPath).Replace('\','/') -cne "$result/000003-Applied.json" -or
        $request.appliedSha256 -cne $hashes["$result/000003-Applied.json"]){throw 'recovery_source:request_applied'}
    if($worker.requestSha256 -cne $hashes["$result/cpu-request.json"] -or $workerStarted.requestSha256 -cne $hashes["$result/cpu-request.json"]){throw 'recovery_source:worker_request'}
    if(([string]$completed.work.workerResult.path).Replace('\','/') -cne "$result/cpu-worker-result.json" -or
        $completed.work.workerResult.sha256 -cne $hashes["$result/cpu-worker-result.json"]){throw 'recovery_source:worker_binding'}
    if($worker.cleanupConfirmed -isnot [bool] -or -not $worker.cleanupConfirmed -or $null -eq $worker.cleanupErrors -or
        $worker.cleanupErrors.Count -ne 0 -or $diagnostic.cleanupConfirmed -isnot [bool] -or -not $diagnostic.cleanupConfirmed){throw 'recovery_source:worker_cleanup'}
    foreach($flag in @('measurementCompleted','cancelled')){
        if($worker.$flag -isnot [bool] -or -not (Test-SourceValue $worker.$flag $completed.work.$flag)){throw 'recovery_source:worker_binding'}
    }
    if(-not (Test-SourceValue $diagnostic.measurementCompleted $worker.measurementCompleted)){throw 'recovery_source:worker_binding'}
    $manifestPath="$cpu/blender-open-data-manifest.json"
    if(([string]$worker.manifestPath).Replace('\','/') -cne $manifestPath -or $worker.manifestSha256 -cne $hashes[$manifestPath]){throw 'recovery_source:worker_manifest'}
    $manifest=Read-SourceJson $manifestPath
    $trace=$manifest.captureTrace
    $context=$trace.stageContext
    if($manifest.schemaVersion -ne 1 -or $trace.captureId -cne $capture -or $context.runId -cne $run -or
        $context.diagnosticSource.runId -cne $run -or $context.diagnosticSource.kind -cne 'gcu_service_diagnostic'){throw 'recovery_source:cpu_identity'}
    if(([string]$context.diagnosticSource.evidenceRelativePath).Replace('\','/') -cne "$result/000003-Applied.json" -or
        $context.diagnosticSource.evidenceSha256 -cne $hashes["$result/000003-Applied.json"] -or
        $context.mode -cne 'gaming' -or $context.requestedPowerLimitW -ne 75 -or $context.stage -cne 'scan' -or $context.measurementIndex -ne 1){throw 'recovery_source:manifest_applied'}
    $cleanup=$trace.cleanup
    if($cleanup.captureReturned -isnot [bool] -or -not $cleanup.captureReturned){throw 'recovery_source:worker_cleanup'}
    foreach($flag in @('nativeLibraryLoadAttempted','temperatureOpenAttempted','emiOpenAttempted','countersOpenAttempted')){
        if($cleanup.$flag -isnot [bool]){throw 'recovery_source:worker_cleanup'}
    }
    if(($cleanup.nativeLibraryLoadAttempted -and ($cleanup.nativeLibraryReleased -isnot [bool] -or -not $cleanup.nativeLibraryReleased)) -or
        ($cleanup.temperatureOpenAttempted -and ($trace.temperatureClose.ok -isnot [bool] -or -not $trace.temperatureClose.ok)) -or
        ($cleanup.emiOpenAttempted -and ($cleanup.emiClosed -isnot [bool] -or -not $cleanup.emiClosed)) -or
        $trace.temperatureClose.ok -eq $false -or $trace.temperatureOpen.cleanup.ok -eq $false -or
        $null -ne $trace.emiCloseError -or $trace.renderTelemetry.counters.closeResult.ok -eq $false -or
        (-not $is077 -and $cleanup.countersOpenAttempted)){throw 'recovery_source:worker_cleanup'}
    if($trace.preparation -isnot [array] -or $trace.preparation.Count -ne 2 -or
        $trace.preparation[0].stage -cne 'blender_download' -or $trace.preparation[1].stage -cne 'scenes_download' -or
        $trace.suites -isnot [array] -or ($is077 -and $trace.suites.Count -ne 1) -or
        (-not $is077 -and $trace.suites.Count -ne 0)){throw 'recovery_source:worker_cleanup'}
    if($is077){
        $suite=$trace.suites[0]
        $counterClose=$trace.renderTelemetry.counters.closeResult
        if($worker.measurementCompleted -or -not $worker.cancelled -or $trace.status -cne 'capture_incomplete' -or
            $trace.cancelled -isnot [bool] -or -not $trace.cancelled -or $null -ne $trace.summary -or
            $suite.phase -cne 'warmup' -or $suite.index -ne 1 -or $suite.status -cne 'incomplete' -or
            -not $cleanup.countersOpenAttempted -or $counterClose.ok -isnot [bool] -or -not $counterClose.ok -or
            $counterClose.attempted -isnot [bool] -or -not $counterClose.attempted){throw 'recovery_source:worker_cleanup'}
        foreach($flag in @('workerJoined','renderPipeStartAttempted','renderPipeClosed')){
            if($suite.$flag -isnot [bool] -or -not $suite.$flag){throw 'recovery_source:worker_cleanup'}
        }
        if($suite.cleanup.terminationAttempted -isnot [bool] -or -not $suite.cleanup.terminationAttempted){throw 'recovery_source:worker_cleanup'}
    }
    foreach($process in @($trace.preparation)+@($trace.suites)){
        $sessionCleanup=$process.cleanup
        if($sessionCleanup -isnot [Collections.IDictionary]){throw 'recovery_source:worker_cleanup'}
        foreach($flag in @('startAttempted','startReturned','completionObserved','sessionDisposed')){
            if($sessionCleanup.$flag -isnot [bool] -or -not $sessionCleanup.$flag){throw 'recovery_source:worker_cleanup'}
        }
        if(($process.activeProcessCount -isnot [int] -and $process.activeProcessCount -isnot [long]) -or
            $process.activeProcessCount -ne 0 -or $sessionCleanup.terminationAttempted -isnot [bool] -or
            $sessionCleanup.terminationSucceeded -isnot [bool] -or
            ($sessionCleanup.terminationAttempted -and -not $sessionCleanup.terminationSucceeded)){throw 'recovery_source:worker_cleanup'}
    }
    $auxPaths=@($paths|Where-Object {$_ -clike "$cpu/preparation/*" -or $_ -clike "$cpu/suites/*"})
    $seen.Clear()
    foreach($file in $manifest.evidenceFiles){
        $path="$cpu/"+([string]$file.path).Replace('\','/')
        if($path -cnotin $auxPaths -or -not $seen.Add($path)){throw 'recovery_source:manifest_file_list'}
        if($file.exists -isnot [bool] -or -not $file.exists -or $null -ne $file.error -or
            $file.sha256 -cne $hashes[$path] -or $file.sizeBytes -ne $BytesByPath[$path].Length){throw 'recovery_source:manifest_file_digest'}
    }
    if($seen.Count -ne $auxPaths.Count){throw 'recovery_source:manifest_file_list'}
    $observations=@{}
    foreach($stage in @('Baseline','Applied')){
        $prefix=if($stage -ceq 'Baseline'){'000001-Baseline'}else{'000003-Applied'}
        $number=if($stage -ceq 'Baseline'){'0001'}else{'0002'}
        $observation=$records["$prefix.json"].value
        if(-not (Test-SourceValue $observation $completed.observations.$stage)){throw 'recovery_source:observation_binding'}
        if($observation.valid -isnot [bool] -or -not $observation.valid -or $observation.serviceOnly){throw 'recovery_source:observation_state'}
        if($observation.identity -cnotmatch '\A[0-9A-F]{64}\z' -or $observation.identityBefore -cne $observation.identity -or
            $observation.identityAfter -cne $observation.identity -or ($stage -ceq 'Applied' -and $observation.identity -cne $observations.Baseline.identity)){throw 'recovery_source:observation_identity'}
        $snapshot=ConvertFrom-GcuProfileBytes -ProfileBytes $BytesByPath["$result/$prefix-$number-profile.bin"] -MainOptionBytes $BytesByPath["$result/$prefix-$number-mainOption.bin"]
        foreach($field in @('profileSha256','mainOptionSha256','name','activated','pl1','pl2','pl4','amdSpl','amdSppt')){
            if(-not (Test-SourceValue $observation.snapshot.$field $snapshot.$field)){throw 'recovery_source:observation_snapshot'}
        }
        foreach($part in @('profile','mainOption')){
            if($observation.snapshot.($part+'File') -cne "$prefix-$number-$part.bin"){throw 'recovery_source:observation_snapshot'}
        }
        $expectedPl1=if($stage -ceq 'Baseline'){80}else{75}
        if(-not (Test-SourceValue $observation.firmware @($expectedPl1,80,165))){throw 'recovery_source:observation_firmware'}
        $reports=@(foreach($state in @($observation.before,$observation.after)){
            @{service=@{code='cached_status_received';operatingMode=$state.OperatingMode;fields=$state}}
        })
        # 旧valid已包含读取器关闭结果，投影未另存关闭字段；这里只复核已有完整观察。
        $normalized=ConvertTo-GcuObservation -Before $reports[0] -After $reports[1] -Snapshot $snapshot -Firmware $observation.firmware -FirmwareClosed $observation.valid -Identity $observation.identity
        if(-not $normalized.valid -or $normalized.before.OperatingMode -ne 1 -or $normalized.before.GamingProfileIndex -ne 0 -or
            $normalized.before.CPU_PL1Minimum -gt 75 -or $normalized.before.CPU_PL1Maximum -lt 80 -or $observation.observedStates.Count -lt 2){throw 'recovery_source:observation_state'}
        foreach($state in @($observation.before,$observation.after)+@($observation.observedStates)){
            if(-not (Test-SourceValue $state $normalized.before)){throw 'recovery_source:observation_state'}
            foreach($field in $normalized.before.Keys){$state[$field]=$normalized.before[$field]}
        }
        if($stage -ceq 'Baseline'){
            $comparison=Compare-GcuProfileSnapshot $snapshot $snapshot Restored
        }else{
            $comparison=Compare-GcuProfileSnapshot $observations.Baseline.snapshot $snapshot Applied
            foreach($field in $normalized.before.Keys){
                if($field -cne 'CPU_PL1' -and -not (Test-SourceValue $normalized.before[$field] $observations.Baseline.before[$field])){throw 'recovery_source:observation_state'}
            }
        }
        if(-not $comparison.matched){throw 'recovery_source:observation_snapshot'}
        $observation.snapshot=$snapshot
        $observations[$stage]=$observation
    }
    $source=[pscustomobject]@{
        runId=$run;identity=$observations.Baseline.identity;baseline=$observations.Baseline;applied=$observations.Applied
        files=@(foreach($path in $paths){[pscustomobject]@{path=$path;sha256=$hashes[$path]}})
    }
    $source.PSTypeNames.Insert(0,'Gcu.VerifiedRecoverySource')
    return $source
}

function Read-GcuRecoverySource {
    [CmdletBinding()]
    param([string]$SourceRunId='6eba6d12-7037-4f37-b131-64d72b4d8ccc')
    $bytes=@{}
    foreach($relative in Get-GcuRecoverySourcePaths -SourceRunId $SourceRunId){
        $path=Join-Path $script:GcuRecoverySourceWorkspace $relative
        if(-not [IO.File]::Exists($path)){throw 'recovery_source:missing_file'}
        for($part=$path;$part;$part=[IO.Path]::GetDirectoryName($part)){
            if([IO.File]::GetAttributes($part) -band [IO.FileAttributes]::ReparsePoint){throw 'recovery_source:reparse_path'}
        }
        $bytes[$relative]=[IO.File]::ReadAllBytes($path)
    }
    ConvertTo-GcuVerifiedRecoverySource -BytesByPath $bytes -WorkspaceRoot $script:GcuRecoverySourceWorkspace -SourceRunId $SourceRunId
}
