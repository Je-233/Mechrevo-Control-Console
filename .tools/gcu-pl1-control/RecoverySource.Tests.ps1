#Requires -Version 7.5
. (Join-Path $PSScriptRoot 'TestSupport.ps1')
$sourceScript=Join-Path $PSScriptRoot 'RecoverySource.ps1'
Check 'fixed recovery source entry exists' { Assert (Test-Path -LiteralPath $sourceScript) }
if($script:failed){Finish-Tests}
. $sourceScript

$workspace=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$run='6eba6d12-7037-4f37-b131-64d72b4d8ccc'
$result='.tools/gcu-pl1-control/results/6eba6d1270374f37b13164d72b4d8ccc'
$package='.tools/gcu-pl1-control/packages/6eba6d1270374f37b13164d72b4d8ccc'
$cpu='.tools/blender/results/blender-cpu-stage-9f7f42f797364b21a619c7426fe8d916'
$testRoot=Join-Path $workspace ('.tools/gcu-independent-recovery-20261204/continuation/source-runtime/fixture-'+[Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($testRoot)
$originals=@{}
foreach($directory in @($result,$package,$cpu)){
    foreach($file in Get-ChildItem -LiteralPath (Join-Path $workspace $directory) -Recurse -File){
        $relative=[IO.Path]::GetRelativePath($workspace,$file.FullName).Replace('\','/')
        $originals[$relative]=[IO.File]::ReadAllBytes($file.FullName)
        $target=Join-Path $testRoot $relative
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target))
        [IO.File]::WriteAllBytes($target,$originals[$relative])
    }
}
$script:sourceInputs=$null
function Reset-SourceInputs {
    $script:sourceInputs=@{}
    foreach($path in $originals.Keys){$script:sourceInputs[$path]=$originals[$path].Clone()}
}
function Read-TestJson([string]$Path){
    [Text.Encoding]::UTF8.GetString($script:sourceInputs[$Path])|ConvertFrom-Json -AsHashtable -DateKind String -Depth 100
}
function Write-TestJson([string]$Path,$Value){
    $script:sourceInputs[$Path]=[Text.Encoding]::UTF8.GetBytes((ConvertTo-Json -InputObject $Value -Depth 100))
}
function Test-Digest([string]$Path){[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($script:sourceInputs[$Path]))}
function Rebind-Diagnostic {
    $diagnostic=Read-TestJson "$result/cpu-diagnostic.json"
    foreach($file in $diagnostic.files){$file.sha256=Test-Digest $file.path.Replace('\','/')}
    Write-TestJson "$result/cpu-diagnostic.json" $diagnostic
}
function Rebind-Worker {
    $completion=Read-TestJson "$result/completion.json"
    $completion.value.work.workerResult.sha256=Test-Digest "$result/cpu-worker-result.json"
    Write-TestJson "$result/completion.json" $completion
    $finished=Read-TestJson "$result/000006-Finished.json"
    $finished.value=$completion.value
    Write-TestJson "$result/000006-Finished.json" $finished
    Rebind-Diagnostic
}
function Rebind-Applied {
    $applied=Read-TestJson "$result/000003-Applied.json"
    $request=Read-TestJson "$result/cpu-request.json"
    $request.appliedSha256=Test-Digest "$result/000003-Applied.json"
    Write-TestJson "$result/cpu-request.json" $request
    $manifest=Read-TestJson "$cpu/blender-open-data-manifest.json"
    $manifest.captureTrace.stageContext.diagnosticSource.evidenceSha256=$request.appliedSha256
    Write-TestJson "$cpu/blender-open-data-manifest.json" $manifest
    $worker=Read-TestJson "$result/cpu-worker-result.json"
    $worker.requestSha256=Test-Digest "$result/cpu-request.json"
    $worker.manifestSha256=Test-Digest "$cpu/blender-open-data-manifest.json"
    Write-TestJson "$result/cpu-worker-result.json" $worker
    $started=Read-TestJson "$result/cpu-worker-started.once"
    $started.requestSha256=$worker.requestSha256
    Write-TestJson "$result/cpu-worker-started.once" $started
    $completion=Read-TestJson "$result/completion.json"
    $completion.value.observations.Applied=$applied.value
    Write-TestJson "$result/completion.json" $completion
    Rebind-Worker
}
function Read-TestSource { ConvertTo-GcuVerifiedRecoverySource -BytesByPath $script:sourceInputs -WorkspaceRoot $workspace }
function Reject-Source([string]$Reason){
    $caught=$false
    try{Read-TestSource|Out-Null}catch{
        $caught=$true
        if($_.Exception.Message -notlike "*${Reason}*"){throw "Expected $Reason, got $($_.Exception.Message)"}
    }
    Assert $caught
}

Reset-SourceInputs
Check 'verified source reparses raw bytes and binds all 27 historical files' {
    $source=Read-TestSource
    Assert ($source.PSTypeNames -contains 'Gcu.VerifiedRecoverySource')
    Assert ($source.runId -ceq $run)
    Assert ($source.identity -ceq 'D6B1C6FFD760D392F4601B04E3880CF594069A66E0A1E902DDB94CEE17BE2B4B')
    Assert ($source.baseline.snapshot.pl1 -eq 80 -and $source.applied.snapshot.pl1 -eq 75)
    Assert ($source.baseline.snapshot.profileBytes -is [byte[]])
    Assert ($source.applied.snapshot.mainOptionBytes -is [byte[]])
    Assert ($source.baseline.snapshot.nodes['/CPU/PL1'] -ceq 'number:8e1')
    Assert ($source.applied.snapshot.nodes['/CPU/PL1'] -ceq 'number:75e0')
    Assert ($source.baseline.before -is [Collections.IDictionary])
    Assert ($source.files.Count -eq 27 -and $originals.Count -eq 27)
    foreach($file in $source.files){
        Assert (-not [IO.Path]::IsPathRooted($file.path))
        Assert ($file.sha256 -ceq (Test-Digest $file.path.Replace('\','/')))
    }
}
Check 'source state integers match normalized Int32 observations' {
    $source=Read-TestSource
    foreach($observation in @($source.baseline,$source.applied)){
        $expectedPl1=[int]$observation.snapshot.pl1
        foreach($state in @($observation.before,$observation.after)+@($observation.observedStates)){
            Assert ([object]::Equals($state.CPU_PL1,$expectedPl1))
            foreach($field in $state.Keys){
                if($field -cne 'ProfileName'){Assert ($state[$field] -is [int])}
            }
        }
    }
    Assert ($source.files.Count -eq 27)
}
Check 'public entry reads isolated originals without the old 5587 source inputs' {
    $launch=Read-TestJson "$package/launch-completion.json"
    $launch.runPath=Join-Path $testRoot $result
    [IO.File]::WriteAllText((Join-Path $testRoot "$package/launch-completion.json"),($launch|ConvertTo-Json))
    $script:GcuRecoverySourceWorkspace=$testRoot
    $source=Read-GcuRecoverySource
    Assert ($source.runId -ceq $run -and $source.files.Count -eq 27)
    Assert (-not (Test-Path -LiteralPath (Join-Path $testRoot '.tools/gcu-pl1-control/PersistentMqtt.ps1')))
}
Check 'public entry does not accept an alternate old run' {
    Assert-Rejected {Read-GcuRecoverySource -RunId ([Guid]::NewGuid())}
    Assert-Rejected {Read-GcuRecoverySource 'other-run'}
}
Check 'fixed package digest rejects changed package bytes' {
    Reset-SourceInputs
    $script:sourceInputs["$package/package.json"]=[byte[]]($script:sourceInputs["$package/package.json"]+32)
    Reject-Source 'package_digest'
}
foreach($missing in @("$package/launch.once","$package/launch-completion.json","$result/cpu-worker-result.json","$cpu/blender-open-data-manifest.json","$cpu/preparation/scenes_download.stderr.txt")){
    Check "missing source file rejects: $missing" {
        Reset-SourceInputs
        $script:sourceInputs.Remove($missing)
        Reject-Source 'missing_file'
    }
}
Check 'launch completion cannot point to a different run' {
    Reset-SourceInputs
    $value=Read-TestJson "$package/launch-completion.json";$value.runPath=Join-Path $workspace '.tools/other'
    Write-TestJson "$package/launch-completion.json" $value
    Reject-Source 'launch_binding'
}
Check 'diagnostic rejects changed raw profile bytes' {
    Reset-SourceInputs
    $script:sourceInputs["$result/000001-Baseline-0001-profile.bin"]=[byte[]]($script:sourceInputs["$result/000001-Baseline-0001-profile.bin"]+32)
    Reject-Source 'diagnostic_file_digest'
}
Check 'diagnostic file list must cover every control evidence file' {
    Reset-SourceInputs
    $value=Read-TestJson "$result/cpu-diagnostic.json"
    $value.files=@($value.files|Where-Object {$_.path -notlike '*completion.json'})
    Write-TestJson "$result/cpu-diagnostic.json" $value
    Reject-Source 'diagnostic_file_list'
}
Check 'diagnostic cannot redirect an input outside the fixed source set' {
    Reset-SourceInputs
    $value=Read-TestJson "$result/cpu-diagnostic.json";$value.files[0].path='../outside.json'
    Write-TestJson "$result/cpu-diagnostic.json" $value
    Reject-Source 'diagnostic_file_list'
}
Check 'request applied hash must match the original phase' {
    Reset-SourceInputs
    $value=Read-TestJson "$result/cpu-request.json";$value.appliedSha256='0'*64
    Write-TestJson "$result/cpu-request.json" $value;Rebind-Diagnostic
    Reject-Source 'request_applied'
}
Check 'worker result must belong to the original capture' {
    Reset-SourceInputs
    $value=Read-TestJson "$result/cpu-worker-result.json";$value.captureId=[Guid]::NewGuid().ToString('D')
    Write-TestJson "$result/cpu-worker-result.json" $value;Rebind-Worker
    Reject-Source 'cpu_identity'
}
Check 'worker result must bind the original request digest' {
    Reset-SourceInputs
    $value=Read-TestJson "$result/cpu-worker-result.json";$value.requestSha256='0'*64
    Write-TestJson "$result/cpu-worker-result.json" $value;Rebind-Worker
    Reject-Source 'worker_request'
}
foreach($flag in @('settled','cleanupConfirmed')){
    Check "completion requires $flag before recovery" {
        Reset-SourceInputs
        $value=Read-TestJson "$result/completion.json";$value.value.work[$flag]=$false
        Write-TestJson "$result/completion.json" $value
        $finished=Read-TestJson "$result/000006-Finished.json";$finished.value=$value.value
        Write-TestJson "$result/000006-Finished.json" $finished;Rebind-Diagnostic
        Reject-Source 'completion_state'
    }
}
Check 'completion refuses an already attempted restore' {
    Reset-SourceInputs
    $value=Read-TestJson "$result/completion.json";$value.value.restoreAttempted=$true
    Write-TestJson "$result/completion.json" $value
    $finished=Read-TestJson "$result/000006-Finished.json";$finished.value=$value.value
    Write-TestJson "$result/000006-Finished.json" $finished;Rebind-Diagnostic
    Reject-Source 'completion_state'
}
Check 'worker cleanup cannot be inferred from completion alone' {
    Reset-SourceInputs
    $value=Read-TestJson "$result/cpu-worker-result.json";$value.cleanupConfirmed=$false
    Write-TestJson "$result/cpu-worker-result.json" $value;Rebind-Worker
    Reject-Source 'worker_cleanup'
}
Check 'diagnostic field source cannot be relabelled as simulation' {
    Reset-SourceInputs
    $value=Read-TestJson "$result/cpu-diagnostic.json";$value.inputKind='offline_simulation'
    Write-TestJson "$result/cpu-diagnostic.json" $value
    Reject-Source 'cpu_identity'
}
Check 'manifest digest must match the worker result' {
    Reset-SourceInputs
    $script:sourceInputs["$cpu/blender-open-data-manifest.json"]=[byte[]]($script:sourceInputs["$cpu/blender-open-data-manifest.json"]+32)
    Reject-Source 'worker_manifest'
}
Check 'manifest source must bind the original applied evidence' {
    Reset-SourceInputs
    $value=Read-TestJson "$cpu/blender-open-data-manifest.json"
    $value.captureTrace.stageContext.diagnosticSource.evidenceSha256='0'*64
    Write-TestJson "$cpu/blender-open-data-manifest.json" $value
    $worker=Read-TestJson "$result/cpu-worker-result.json";$worker.manifestSha256=Test-Digest "$cpu/blender-open-data-manifest.json"
    Write-TestJson "$result/cpu-worker-result.json" $worker;Rebind-Worker
    Reject-Source 'manifest_applied'
}
Check 'manifest auxiliary evidence digest is checked' {
    Reset-SourceInputs
    $script:sourceInputs["$cpu/preparation/scenes_download.stderr.txt"]=[byte[]]($script:sourceInputs["$cpu/preparation/scenes_download.stderr.txt"]+32)
    Reject-Source 'manifest_file_digest'
}
foreach($mutation in @('identity','firmware','state','snapshot')){
    Check "baseline rejects inconsistent $mutation even with rebound outer hashes" {
        Reset-SourceInputs
        $value=Read-TestJson "$result/000001-Baseline.json"
        switch($mutation){
            identity {$value.value.identityAfter='0'*64}
            firmware {$value.value.firmware[0]=75}
            state {$value.value.observedStates[0].CPU_PL1=75}
            snapshot {$value.value.snapshot.pl1=75}
        }
        Write-TestJson "$result/000001-Baseline.json" $value
        $completion=Read-TestJson "$result/completion.json";$completion.value.observations.Baseline=$value.value
        Write-TestJson "$result/completion.json" $completion
        $finished=Read-TestJson "$result/000006-Finished.json";$finished.value=$completion.value
        Write-TestJson "$result/000006-Finished.json" $finished;Rebind-Diagnostic
        Reject-Source ('observation_'+$mutation)
    }
}
foreach($mutation in @('nonPl1Profile','mainOption','additionalStatePl1','serviceRange')){
    Check "applied rejects $mutation after all linked hashes are rebound" {
        Reset-SourceInputs
        $applied=Read-TestJson "$result/000003-Applied.json"
        switch($mutation){
            nonPl1Profile {
                $profile=Read-TestJson "$result/000003-Applied-0002-profile.bin"
                $profile['unexpectedField']='external-change'
                Write-TestJson "$result/000003-Applied-0002-profile.bin" $profile
                $applied.value.snapshot.profileSha256=Test-Digest "$result/000003-Applied-0002-profile.bin"
            }
            mainOption {
                $path="$result/000003-Applied-0002-mainOption.bin"
                $script:sourceInputs[$path]=[byte[]]($script:sourceInputs[$path]+32)
                $applied.value.snapshot.mainOptionSha256=Test-Digest $path
            }
            additionalStatePl1 {$applied.value.observedStates[2].CPU_PL1=80}
            serviceRange {
                foreach($state in @($applied.value.before,$applied.value.after)+@($applied.value.observedStates)){
                    $state.CPU_PL2Maximum=90
                }
            }
        }
        Write-TestJson "$result/000003-Applied.json" $applied
        Rebind-Applied
        $reason=if($mutation -in @('nonPl1Profile','mainOption')){'observation_snapshot'}else{'observation_state'}
        Reject-Source $reason
    }
}
Check 'manifest cleanup cannot contradict the worker cleanup flag' {
    Reset-SourceInputs
    $value=Read-TestJson "$cpu/blender-open-data-manifest.json"
    $value.captureTrace.temperatureClose.ok=$false
    Write-TestJson "$cpu/blender-open-data-manifest.json" $value
    $worker=Read-TestJson "$result/cpu-worker-result.json"
    $worker.manifestSha256=Test-Digest "$cpu/blender-open-data-manifest.json"
    Write-TestJson "$result/cpu-worker-result.json" $worker
    Rebind-Worker
    Reject-Source 'worker_cleanup'
}
foreach($mutation in @('active_process','second_active_process','active_unknown','session_not_disposed','cleanup_missing',
    'start_not_attempted','start_unknown','completion_unknown','termination_failed','preparation_missing','suite_present',
    'emi_close_error','counter_close_failed','temperature_open_cleanup_failed','temperature_close_failed_without_open')){
    Check "manifest rejects $mutation despite rebound cleanup summaries" {
        Reset-SourceInputs
        $value=Read-TestJson "$cpu/blender-open-data-manifest.json"
        $trace=$value.captureTrace
        switch($mutation){
            active_process {$trace.preparation[0].activeProcessCount=1}
            second_active_process {$trace.preparation[1].activeProcessCount=1}
            active_unknown {$trace.preparation[0].activeProcessCount=$null}
            session_not_disposed {$trace.preparation[0].cleanup.sessionDisposed=$false}
            cleanup_missing {$trace.preparation[0].Remove('cleanup')}
            start_not_attempted {$trace.preparation[0].cleanup.startAttempted=$false}
            start_unknown {$trace.preparation[0].cleanup.startReturned=$false}
            completion_unknown {$trace.preparation[0].cleanup.completionObserved=$false}
            termination_failed {$trace.preparation[0].cleanup.terminationAttempted=$true}
            preparation_missing {$trace.preparation=@()}
            suite_present {$trace.suites=@(@{})}
            emi_close_error {$trace.emiCloseError='synthetic-close-error'}
            counter_close_failed {$trace.renderTelemetry.counters.closeResult.ok=$false}
            temperature_open_cleanup_failed {$trace.temperatureOpen.cleanup=@{ok=$false}}
            temperature_close_failed_without_open {$trace.cleanup.temperatureOpenAttempted=$false;$trace.temperatureClose.ok=$false}
        }
        Write-TestJson "$cpu/blender-open-data-manifest.json" $value
        $worker=Read-TestJson "$result/cpu-worker-result.json"
        $worker.manifestSha256=Test-Digest "$cpu/blender-open-data-manifest.json"
        Write-TestJson "$result/cpu-worker-result.json" $worker
        Rebind-Worker
        Reject-Source 'worker_cleanup'
    }
}
Check 'completion cannot add an unrecorded restored observation' {
    Reset-SourceInputs
    $completion=Read-TestJson "$result/completion.json"
    $completion.value.observations.Restored=$completion.value.observations.Baseline
    Write-TestJson "$result/completion.json" $completion
    $finished=Read-TestJson "$result/000006-Finished.json"
    $finished.value=$completion.value
    Write-TestJson "$result/000006-Finished.json" $finished
    Rebind-Diagnostic
    Reject-Source 'completion_binding'
}
Check 'completion must retain the recorded BeforeRestore observation' {
    Reset-SourceInputs
    $completion=Read-TestJson "$result/completion.json"
    $completion.value.observations.BeforeRestore=$completion.value.observations.Baseline
    Write-TestJson "$result/completion.json" $completion
    $finished=Read-TestJson "$result/000006-Finished.json"
    $finished.value=$completion.value
    Write-TestJson "$result/000006-Finished.json" $finished
    Rebind-Diagnostic
    Reject-Source 'completion_binding'
}
Check 'reading and rejection leave every old original byte unchanged' {
    foreach($path in $originals.Keys){
        $now=[IO.File]::ReadAllBytes((Join-Path $workspace $path))
        Assert ([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($now)) -ceq [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($originals[$path])))
    }
}
Write-Output "Isolated source fixture: $testRoot"
Finish-Tests
