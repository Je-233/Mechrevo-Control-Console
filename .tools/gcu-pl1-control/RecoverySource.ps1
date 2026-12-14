#Requires -Version 7.5
. (Join-Path $PSScriptRoot 'ProfileSnapshot.ps1')
. (Join-Path $PSScriptRoot 'OfflineFlow.ps1')
$script:GcuRecoverySourceWorkspace=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))

function Resolve-GcuRecoverySourcePath([string]$Root,[string]$Relative) {
    $full=[IO.Path]::GetFullPath((Join-Path $Root $Relative))
    if([IO.Path]::IsPathRooted($Relative) -or $Relative.Contains(':') -or
        -not $full.StartsWith([IO.Path]::TrimEndingDirectorySeparator($Root)+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase) -or
        [IO.Path]::GetRelativePath($Root,$full).Replace('\','/') -cne $Relative){throw 'recovery_source:path'}
    for($part=$full;$part;$part=[IO.Path]::GetDirectoryName($part)){
        if((Test-Path -LiteralPath $part) -and ([IO.File]::GetAttributes($part) -band [IO.FileAttributes]::ReparsePoint)){throw 'recovery_source:reparse_path'}
    }
    return $full
}

function Get-GcuRecoverySourcePaths {
    param([ValidateScript({$_ -ne [Guid]::Empty})][Guid]$SourceRunId='6eba6d12-7037-4f37-b131-64d72b4d8ccc')
    $root=$script:GcuRecoverySourceWorkspace;$runN=$SourceRunId.ToString('N')
    $result=".tools/gcu-pl1-control/results/$runN";$package=".tools/gcu-pl1-control/packages/$runN"
    $oldPackage=Get-Content -LiteralPath (Resolve-GcuRecoverySourcePath $root "$package/package.json") -Raw -ErrorAction Stop|ConvertFrom-Json
    $directories=@($result)
    if($oldPackage.schemaVersion -ge 2){
        $request=Get-Content -LiteralPath (Resolve-GcuRecoverySourcePath $root "$result/cpu-request.json") -Raw -ErrorAction Stop|ConvertFrom-Json
        $capture=[Guid]::Empty
        if(-not [Guid]::TryParseExact($request.captureId,'D',[ref]$capture) -or $capture -eq [Guid]::Empty){throw 'recovery_source:cpu_identity'}
        $directories+=('.tools/blender/results/blender-cpu-stage-'+$capture.ToString('N'))
    }
    $paths=[Collections.Generic.List[string]]::new()
    foreach($relative in $directories){
        $pending=[Collections.Generic.Queue[string]]::new();$pending.Enqueue((Resolve-GcuRecoverySourcePath $root $relative))
        while($pending.Count){
            foreach($entry in Get-ChildItem -LiteralPath $pending.Dequeue() -Force -ErrorAction Stop){
                $path=[IO.Path]::GetRelativePath($root,$entry.FullName).Replace('\','/')
                $null=Resolve-GcuRecoverySourcePath $root $path
                if($entry.PSIsContainer){$pending.Enqueue($entry.FullName)}else{$paths.Add($path)}
            }
        }
    }
    # 历史包依赖来源顺序，保留 results → package → capture 及077的旧尾序。
    $paths|Where-Object {$_ -clike "$result/*"}|Sort-Object -CaseSensitive
    foreach($name in @('launch-completion.json','launch.once','package.json')){"$package/$name"}
    $capturePaths=@($paths|Where-Object {$_ -cnotlike "$result/*"}|Sort-Object -CaseSensitive)
    if($runN -ceq '077ce1b93a4541c6ab578522815742b7'){
        $capturePaths|Where-Object {$_ -cnotlike '*/suites/*'}
        $capturePaths|Where-Object {$_ -clike '*/suites/*'}|Sort-Object -Descending
    }else{$capturePaths}
}

function ConvertTo-GcuVerifiedRecoverySource {
    [CmdletBinding()]
    param([Parameter(Mandatory)][Collections.IDictionary]$BytesByPath,[Parameter(Mandatory)][string]$WorkspaceRoot,
        [ValidateScript({$_ -ne [Guid]::Empty})][Guid]$SourceRunId='6eba6d12-7037-4f37-b131-64d72b4d8ccc')
    $run=$SourceRunId.ToString('D')
    $is077=$run -ceq '077ce1b9-3a45-41c6-ab57-8522815742b7'
    $is6eba=$run -ceq '6eba6d12-7037-4f37-b131-64d72b4d8ccc'
    $result='.tools/gcu-pl1-control/results/'+$run.Replace('-','')
    $package='.tools/gcu-pl1-control/packages/'+$run.Replace('-','')
    $hashes=@{}
    foreach($path in $BytesByPath.Keys){
        $null=Resolve-GcuRecoverySourcePath $WorkspaceRoot $path
        if($BytesByPath[$path] -isnot [byte[]]){throw 'recovery_source:missing_file'}
        $hashes[$path]=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($BytesByPath[$path]))
    }
    $packageHash=$hashes["$package/package.json"]
    if(($is077 -and $packageHash -cne '28C95795B5EB853877508DF7745BBE33F9D33E818A577F7400B4938593BEA288') -or
        ($is6eba -and $packageHash -cne 'AF0848FFD51CD3C6FB4E5507D74D5C1F7F32FFE5A0BD8D6070261BAFBBE1389B')){throw 'recovery_source:package_digest'}
    function Read-SourceJson([string]$Path){
        if(-not $BytesByPath.Contains($Path)){throw 'recovery_source:missing_file'}
        $text=[Text.UTF8Encoding]::new($false,$true).GetString($BytesByPath[$Path]).TrimStart([char]0xFEFF)
        ConvertFrom-Json -InputObject $text -AsHashtable -DateKind String -Depth 100 -ErrorAction Stop
    }
    function Test-SourceValue($Left,$Right){
        [Text.Json.Nodes.JsonNode]::DeepEquals(
            [Text.Json.Nodes.JsonNode]::Parse((ConvertTo-Json -InputObject $Left -Depth 100 -Compress)),
            [Text.Json.Nodes.JsonNode]::Parse((ConvertTo-Json -InputObject $Right -Depth 100 -Compress)))
    }
    $oldPackage=Read-SourceJson "$package/package.json"
    $version=$oldPackage.schemaVersion;$scope=$oldPackage.scope;$power=$scope.applyPl1
    if($version -notin @(1,2,3,4) -or $power -notin @(60,75) -or ($version -lt 3 -and $power -ne 75) -or
        $scope.operatingMode -ne 1 -or $scope.profileIndex -ne 0 -or $scope.restorePl1 -ne 80 -or
        $scope.formalEligible -isnot [bool] -or $scope.formalEligible -or $oldPackage.status -cne 'prepared' -or
        $oldPackage.executed -isnot [bool] -or $oldPackage.executed -or
        ($version -eq 1 -and $scope.load -ne $false) -or ($version -ge 2 -and ($scope.load -ne $true -or $oldPackage.inputKind -cne 'field_diagnostic')) -or
        ($version -eq 2 -and $scope.kind -cne 'cpu_gaming75_4w3s') -or
        ($version -eq 3 -and $scope.kind -cne "cpu_gaming${power}_monster_probe_v1")){throw 'recovery_source:package_scope'}
    if($version -eq 4){
        $expected=@{kind="cpu_gaming${power}_4w3s_v1";operatingMode=1;profileIndex=0;applyPl1=[int]$power;restorePl1=80;warmups=4;scoring=3;
            scenes=@('monster','junkshop','classroom');energyIntervalMilliseconds=250;load=$true;openOfficialUi=$false;
            serviceMaySaveOfficialProfileAndLogs=$true;formalEligible=$false}
        if(-not(Test-SourceValue $scope $expected)){throw 'recovery_source:package_scope'}
    }
    $capture=$null;$cpu=$null
    if($version -ge 2){
        $request=Read-SourceJson "$result/cpu-request.json";$captureId=[Guid]::Empty
        if(-not [Guid]::TryParseExact($request.captureId,'D',[ref]$captureId) -or $captureId -eq [Guid]::Empty){throw 'recovery_source:cpu_identity'}
        $capture=$captureId.ToString('D');$cpu='.tools/blender/results/blender-cpu-stage-'+$captureId.ToString('N')
    }
    $paths=@($BytesByPath.Keys|Where-Object {$_ -clike "$result/*"}|Sort-Object -CaseSensitive)
    $paths+=@('launch-completion.json','launch.once','package.json')|ForEach-Object {"$package/$_"}
    if($cpu){
        $cpuPaths=@($BytesByPath.Keys|Where-Object {$_ -clike "$cpu/*"}|Sort-Object -CaseSensitive)
        if($is077){$paths+=@($cpuPaths|Where-Object {$_ -cnotlike '*/suites/*'});$paths+=@($cpuPaths|Where-Object {$_ -clike '*/suites/*'}|Sort-Object -Descending)}else{$paths+=$cpuPaths}
    }
    foreach($path in $paths){if(-not $BytesByPath.Contains($path)){throw 'recovery_source:missing_file'}}
    if($paths.Count -ne $BytesByPath.Count){throw 'recovery_source:file_list'}
    $launch=Read-SourceJson "$package/launch-completion.json"
    $launchedAt=[DateTimeOffset]::MinValue
    if($oldPackage.packageId -cne $run -or $launch.packageId -cne $run -or $launch.status -cne 'failed' -or
        -not [DateTimeOffset]::TryParse([Text.Encoding]::UTF8.GetString($BytesByPath["$package/launch.once"]).Trim(),[ref]$launchedAt) -or
        -not [StringComparer]::OrdinalIgnoreCase.Equals($launch.runPath,[IO.Path]::GetFullPath((Join-Path $WorkspaceRoot $result)))){throw 'recovery_source:launch_binding'}
    if(-not $BytesByPath.Contains("$result/started.once")){throw 'recovery_source:missing_file'}
    if([Text.Encoding]::UTF8.GetString($BytesByPath["$result/started.once"]).Trim() -cne $run){throw 'recovery_source:run_identity'}
    if($version -ge 2){
    foreach($name in @('cpu-worker-result.json','cpu-request.json')){if(-not $BytesByPath.Contains("$result/$name")){throw 'recovery_source:missing_file'}}
    if(-not $BytesByPath.Contains("$cpu/blender-open-data-manifest.json")){throw 'recovery_source:missing_file'}
    $diagnostic=Read-SourceJson "$result/cpu-diagnostic.json"
    $controlPaths=@($paths|Where-Object {$_ -clike "$result/*" -and [IO.Path]::GetFileName($_) -cnotin @('cpu-diagnostic.json','cpu-worker-started.once','cpu-stdout.log','cpu-stderr.log')})
    $seen=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach($file in $diagnostic.files){
        $path=([string]$file.path).Replace('\','/')
        if($path -cnotin $controlPaths -or -not $seen.Add($path)){throw 'recovery_source:diagnostic_file_list'}
    }
    if($seen.Count -ne $controlPaths.Count){throw 'recovery_source:diagnostic_file_list'}
    foreach($file in $diagnostic.files){
        if(-not $BytesByPath.Contains($file.path.Replace('\','/'))){throw 'recovery_source:missing_file'}
        if($file.sha256 -cne $hashes[$file.path.Replace('\','/')]){throw 'recovery_source:diagnostic_file_digest'}
    }
    }
    $records=@{};$stagePaths=@{}
    foreach($path in $paths|Where-Object {$_ -clike "$result/*" -and [IO.Path]::GetFileName($_) -cmatch '^\d{6}-[A-Za-z0-9]+\.json$'}){
        $stage=[IO.Path]::GetFileNameWithoutExtension($path).Substring(7);$record=Read-SourceJson $path
        if($record.runId -cne $run -or $record.stage -cne $stage -or $records.ContainsKey($stage)){throw 'recovery_source:run_identity'}
        if($stage -cnotin @('Baseline','BeforeApply','Applied','BeforeRestore','Protocol','Finished') -and
            $stage -cnotmatch '^(?:Wait\d+|(?:Apply|Restore)(?:Identity|Pending\d+))$'){throw 'recovery_source:stage'}
        $records[$stage]=$record;$stagePaths[$stage]=$path
    }
    foreach($stage in @('Baseline','BeforeApply','Applied','Protocol','Finished')){if(-not $records.ContainsKey($stage)){throw 'recovery_source:missing_file'}}
    $completion=Read-SourceJson "$result/completion.json";$completed=$completion.value
    if($completion.runId -cne $run -or $completion.stage -cne 'Finished' -or -not (Test-SourceValue $completed $records.Finished.value)){throw 'recovery_source:completion_binding'}
    $observationStages=@($records.Keys|Where-Object {$_ -cnotin @('BeforeApply','Protocol','Finished')})
    if($completed.observations -isnot [Collections.IDictionary] -or $completed.observations.Count -ne $observationStages.Count){throw 'recovery_source:completion_binding'}
    foreach($stage in $observationStages){
        $value=$records[$stage].value
        if(-not (Test-SourceValue $completed.observations.$stage $value)){throw 'recovery_source:completion_binding'}
        if($stage -cnotin @('Baseline','Applied') -and $null -ne $value.snapshot){
            foreach($part in @('profile','mainOption')){
                $name=[string]$value.snapshot.($part+'File')
                if([IO.Path]::GetFileName($name) -cne $name -or -not $BytesByPath.Contains("$result/$name")){throw 'recovery_source:missing_file'}
                if($value.snapshot.($part+'Sha256') -cne $hashes["$result/$name"]){throw 'recovery_source:observation_snapshot'}
            }
        }
    }
    if($completed.inputKind -cne 'field_diagnostic' -or $completed.status -cne 'failed' -or $completed.recovery -cne 'unconfirmed' -or
        $completed.applyAttempted -isnot [bool] -or -not $completed.applyAttempted -or
        $completed.restoreAttempted -isnot [bool] -or $completed.restoreAttempted -or
        $records.BeforeApply.value.PL1 -cne [string]$power){throw 'recovery_source:completion_state'}
    foreach($flag in @('evidenceComplete','closed')){
        if($completed.$flag -isnot [bool] -or -not $completed.$flag){throw 'recovery_source:completion_state'}
    }
    foreach($flag in @('hardwareVerified','recoveryConfirmed','FormalEligible','ConcurrencyVerified','requestCorrelated','serviceFreshnessConfirmed')){
        if($completed.$flag -isnot [bool] -or $completed.$flag){throw 'recovery_source:completion_state'}
    }
    if($version -eq 1 -and $completed.Contains('work')){throw 'recovery_source:completion_state'}
    if($version -ge 2){
    foreach($name in @('cpu-worker-started.once','cpu-stdout.log','cpu-stderr.log')){if(-not $BytesByPath.Contains("$result/$name")){throw 'recovery_source:missing_file'}}
    foreach($flag in @('started','settled','cleanupConfirmed')){
        if($completed.work.$flag -isnot [bool] -or -not $completed.work.$flag){throw 'recovery_source:completion_state'}
    }
    $request=Read-SourceJson "$result/cpu-request.json"
    $worker=Read-SourceJson "$result/cpu-worker-result.json"
    $workerStarted=Read-SourceJson "$result/cpu-worker-started.once"
    foreach($value in @($diagnostic,$request,$worker,$workerStarted)){
        $expectedVersion=if([object]::ReferenceEquals($value,$workerStarted)){1}elseif($version -eq 4){3}elseif($version -eq 3){2}else{1}
        if($value.schemaVersion -ne $expectedVersion -or $value.runId -cne $run -or $value.captureId -cne $capture){throw 'recovery_source:cpu_identity'}
        if($expectedVersion -eq 2 -and $value.diagnosticKind -cne $scope.kind){throw 'recovery_source:cpu_identity'}
        if($expectedVersion -eq 3 -and $value.measurementKind -cne $scope.kind){throw 'recovery_source:cpu_identity'}
    }
    foreach($value in @($diagnostic,$request,$worker)){
        if($value.inputKind -cne 'field_diagnostic' -or $value.packageSha256 -cne $packageHash){throw 'recovery_source:cpu_identity'}
    }
    if($diagnostic.kind -cne 'gcu_cpu_diagnostic'){throw 'recovery_source:cpu_identity'}
    foreach($flag in @('status','recovery','closed','evidenceComplete')){
        if(-not (Test-SourceValue $diagnostic.$flag $completed.$flag)){throw 'recovery_source:completion_state'}
    }
    if(([string]$request.appliedPath).Replace('\','/') -cne $stagePaths.Applied -or
        $request.appliedSha256 -cne $hashes[$stagePaths.Applied]){throw 'recovery_source:request_applied'}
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
    $expectedStage=if($version -eq 3){'diagnostic'}else{'scan'}
    if(([string]$context.diagnosticSource.evidenceRelativePath).Replace('\','/') -cne $stagePaths.Applied -or
        $context.diagnosticSource.evidenceSha256 -cne $hashes[$stagePaths.Applied] -or
        $context.mode -cne 'gaming' -or $context.requestedPowerLimitW -ne $power -or $context.stage -cne $expectedStage -or $context.measurementIndex -ne 1){throw 'recovery_source:manifest_applied'}
    if($version -eq 3){
        $workload=if($power -eq 60){'blender-cpu-5.2.0-monster-probe-60w-5s-v1'}else{'blender-cpu-5.2.0-monster-probe-5s-v1'}
        if($trace.monsterProbe.kind -cne $scope.kind -or $context.workloadId -cne $workload -or
            $context.formalEligible -ne $false -or $context.controlVerified -ne $false -or $null -ne $context.actualAverageClockMHz){throw 'recovery_source:manifest_applied'}
        foreach($flag in @('energySamplingStarted','energySamplingJoined','energyReaderReleased')){
            if($trace.monsterProbe.$flag -isnot [bool]){throw 'recovery_source:worker_cleanup'}
        }
        if($trace.monsterProbe.energySamplingStarted -and (-not $trace.monsterProbe.energySamplingJoined -or -not $trace.monsterProbe.energyReaderReleased)){throw 'recovery_source:worker_cleanup'}
    }
    if($version -eq 4 -and ($context.measurementKind -cne $scope.kind -or $context.workloadId -cne "blender-cpu-5.2.0-full-${power}w-4w3s-v1" -or
        $context.scoreClock -ne $true -or $context.formalEligible -ne $false -or $context.controlVerified -ne $false -or
        $null -ne $context.actualAverageClockMHz -or $null -ne $trace.monsterProbe)){throw 'recovery_source:manifest_applied'}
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
        ($is6eba -and $cleanup.countersOpenAttempted) -or
        ($cleanup.countersOpenAttempted -and ($trace.renderTelemetry.counters.closeResult.ok -ne $true -or $trace.renderTelemetry.counters.closeResult.attempted -ne $true))){throw 'recovery_source:worker_cleanup'}
    if($trace.preparation -isnot [array] -or $trace.preparation.Count -ne 2 -or
        $trace.preparation[0].stage -cne 'blender_download' -or $trace.preparation[1].stage -cne 'scenes_download' -or
        $trace.suites -isnot [array] -or ($is077 -and $trace.suites.Count -ne 1) -or
        ($is6eba -and $trace.suites.Count -ne 0)){throw 'recovery_source:worker_cleanup'}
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
    foreach($suite in $trace.suites){
        if($suite.workerJoined -ne $true -or $suite.renderPipeStartAttempted -isnot [bool] -or
            ($suite.renderPipeStartAttempted -and $suite.renderPipeClosed -ne $true)){throw 'recovery_source:worker_cleanup'}
    }
    $auxPaths=@($paths|Where-Object {$_ -clike "$cpu/preparation/*" -or $_ -clike "$cpu/suites/*"})
    $seen.Clear()
    foreach($file in $manifest.evidenceFiles){
        $path="$cpu/"+([string]$file.path).Replace('\','/')
        if(-not $BytesByPath.Contains($path) -and $file.exists -eq $true){
            $parent=[IO.Path]::GetDirectoryName($path).Replace('\','/')
            if(@($paths|Where-Object {$_ -clike "$parent/*"}).Count){throw 'recovery_source:missing_file'}
            throw 'recovery_source:manifest_file_list'
        }
        if($path -cnotin $auxPaths -or -not $seen.Add($path)){throw 'recovery_source:manifest_file_list'}
        if($file.exists -isnot [bool] -or -not $file.exists -or $null -ne $file.error -or
            $file.sha256 -cne $hashes[$path] -or $file.sizeBytes -ne $BytesByPath[$path].Length){throw 'recovery_source:manifest_file_digest'}
    }
    if($seen.Count -ne $auxPaths.Count){throw 'recovery_source:manifest_file_list'}
    if(-not $BytesByPath.Contains("$cpu/blender-open-data-capture.log")){throw 'recovery_source:missing_file'}
    }
    $observations=@{}
    foreach($stage in @('Baseline','Applied')){
        $observation=$records[$stage].value
        if(-not (Test-SourceValue $observation $completed.observations.$stage)){throw 'recovery_source:observation_binding'}
        if($observation.valid -isnot [bool] -or -not $observation.valid -or $observation.serviceOnly){throw 'recovery_source:observation_state'}
        if($observation.identity -cnotmatch '\A[0-9A-F]{64}\z' -or $observation.identityBefore -cne $observation.identity -or
            $observation.identityAfter -cne $observation.identity -or ($stage -ceq 'Applied' -and $observation.identity -cne $observations.Baseline.identity)){throw 'recovery_source:observation_identity'}
        foreach($part in @('profile','mainOption')){
            $name=[string]$observation.snapshot.($part+'File')
            if([IO.Path]::GetFileName($name) -cne $name -or -not $BytesByPath.Contains("$result/$name")){throw 'recovery_source:missing_file'}
        }
        $snapshot=ConvertFrom-GcuProfileBytes -ProfileBytes $BytesByPath["$result/$($observation.snapshot.profileFile)"] -MainOptionBytes $BytesByPath["$result/$($observation.snapshot.mainOptionFile)"]
        foreach($field in @('profileSha256','mainOptionSha256','name','activated','pl1','pl2','pl4','amdSpl','amdSppt')){
            if(-not (Test-SourceValue $observation.snapshot.$field $snapshot.$field)){throw 'recovery_source:observation_snapshot'}
        }
        $expectedPl1=if($stage -ceq 'Baseline'){80}else{[int]$power}
        if(-not (Test-SourceValue $observation.firmware @($expectedPl1,80,165))){throw 'recovery_source:observation_firmware'}
        $reports=@(foreach($state in @($observation.before,$observation.after)){
            @{service=@{code='cached_status_received';operatingMode=$state.OperatingMode;fields=$state}}
        })
        # 旧valid已包含读取器关闭结果，投影未另存关闭字段；这里只复核已有完整观察。
        $normalized=ConvertTo-GcuObservation -Before $reports[0] -After $reports[1] -Snapshot $snapshot -Firmware $observation.firmware -FirmwareClosed $observation.valid -Identity $observation.identity
        if(-not $normalized.valid -or $normalized.before.OperatingMode -ne 1 -or $normalized.before.GamingProfileIndex -ne 0 -or
            $normalized.before.CPU_PL1Minimum -gt $power -or $normalized.before.CPU_PL1Maximum -lt 80 -or $observation.observedStates.Count -lt 2){throw 'recovery_source:observation_state'}
        foreach($state in @($observation.before,$observation.after)+@($observation.observedStates)){
            if(-not (Test-SourceValue $state $normalized.before)){throw 'recovery_source:observation_state'}
            foreach($field in $normalized.before.Keys){$state[$field]=$normalized.before[$field]}
        }
        if($stage -ceq 'Baseline'){
            $comparison=Compare-GcuProfileSnapshot $snapshot $snapshot Restored
        }else{
            $comparison=Compare-GcuProfileSnapshot $observations.Baseline.snapshot $snapshot Applied -ApplyPl1 $power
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
        baselinePl1=80;appliedPl1=[int]$power
        files=@(foreach($path in $paths){[pscustomobject]@{path=$path;sha256=$hashes[$path]}})
    }
    $source.PSTypeNames.Insert(0,'Gcu.VerifiedRecoverySource')
    return $source
}

function Read-GcuRecoverySource {
    [CmdletBinding()]
    param([ValidateScript({$_ -ne [Guid]::Empty})][Guid]$SourceRunId='6eba6d12-7037-4f37-b131-64d72b4d8ccc')
    $bytes=@{}
    foreach($relative in Get-GcuRecoverySourcePaths -SourceRunId $SourceRunId){
        $path=Resolve-GcuRecoverySourcePath $script:GcuRecoverySourceWorkspace $relative
        if(-not [IO.File]::Exists($path)){throw 'recovery_source:missing_file'}
        $bytes[$relative]=[IO.File]::ReadAllBytes($path)
    }
    ConvertTo-GcuVerifiedRecoverySource -BytesByPath $bytes -WorkspaceRoot $script:GcuRecoverySourceWorkspace -SourceRunId $SourceRunId
}
