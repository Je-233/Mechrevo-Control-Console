#Requires -Version 7.5
. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'RecoverySource.ps1')
$workspace=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$run='077ce1b9-3a45-41c6-ab57-8522815742b7'
$result='.tools/gcu-pl1-control/results/077ce1b93a4541c6ab578522815742b7'
$package='.tools/gcu-pl1-control/packages/077ce1b93a4541c6ab578522815742b7'
$cpu='.tools/blender/results/blender-cpu-stage-9f2db202161d410695c7219e38a231e8'
$originals=@{}
foreach($directory in @($result,$package,$cpu)){
    foreach($file in Get-ChildItem -LiteralPath (Join-Path $workspace $directory) -Recurse -File){
        $relative=[IO.Path]::GetRelativePath($workspace,$file.FullName).Replace('\','/')
        $originals[$relative]=[IO.File]::ReadAllBytes($file.FullName)
    }
}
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
function Remove-TestInput([string]$Path){$script:sourceInputs.Remove($Path)}
function Append-TestByte([string]$Path){$script:sourceInputs[$Path]=[byte[]]($script:sourceInputs[$Path]+0x20)}
function Test-Digest([string]$Path){[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($script:sourceInputs[$Path]))}
function Rebind-Worker {
    $completion=Read-TestJson "$result/completion.json"
    $completion.value.work.workerResult.sha256=Test-Digest "$result/cpu-worker-result.json"
    Write-TestJson "$result/completion.json" $completion
    $finished=Read-TestJson "$result/000006-Finished.json"
    $finished.value=$completion.value
    Write-TestJson "$result/000006-Finished.json" $finished
    $diagnostic=Read-TestJson "$result/cpu-diagnostic.json"
    foreach($file in $diagnostic.files){$file.sha256=Test-Digest $file.path.Replace('\','/')}
    Write-TestJson "$result/cpu-diagnostic.json" $diagnostic
}
function Rebind-Manifest($Manifest){
    Write-TestJson "$cpu/blender-open-data-manifest.json" $Manifest
    $worker=Read-TestJson "$result/cpu-worker-result.json"
    $worker.manifestSha256=Test-Digest "$cpu/blender-open-data-manifest.json"
    Write-TestJson "$result/cpu-worker-result.json" $worker
    Rebind-Worker
}
function Read-TestSource {ConvertTo-GcuVerifiedRecoverySource -SourceRunId $run -BytesByPath $script:sourceInputs -WorkspaceRoot $workspace}
function Reject-Source([string]$Reason){
    $caught=$false
    try{Read-TestSource|Out-Null}catch{
        $caught=$true
        if($_.Exception.Message -notlike "*${Reason}*"){throw "Expected $Reason, got $($_.Exception.Message)"}
    }
    Assert $caught
}
Check '077 fixed source accepts 29 originals and binds aborted suite outputs' {
    Reset-SourceInputs
    $source=Read-TestSource
    Assert ($source.PSTypeNames -contains 'Gcu.VerifiedRecoverySource' -and $source.runId -ceq $run)
    Assert ($source.baseline.snapshot.pl1 -eq 80 -and $source.applied.snapshot.pl1 -eq 75)
    Assert ($source.files.Count -eq 29 -and $originals.Count -eq 29)
    foreach($suffix in @('suites/warmup/01/stdout.json','suites/warmup/01/stderr.txt')){
        $file=@($source.files|Where-Object path -CEQ "$cpu/$suffix")
        Assert ($file.Count -eq 1 -and $file[0].sha256 -ceq (Test-Digest "$cpu/$suffix"))
    }
}
Check '077 public reader uses the selected fixed source' {
    $source=Read-GcuRecoverySource -SourceRunId $run
    Assert ($source.runId -ceq $run -and $source.files.Count -eq 29)
}
Check 'default source stays 6eba with exactly 27 files' {
    $source=Read-GcuRecoverySource
    Assert ($source.runId -ceq '6eba6d12-7037-4f37-b131-64d72b4d8ccc' -and $source.files.Count -eq 27)
}
Check 'unknown source and cross-run input bytes cannot select another recovery source' {
    Reset-SourceInputs
    Assert-Rejected {Read-GcuRecoverySource -SourceRunId 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'}
    Assert-Rejected {Get-GcuRecoverySourcePaths -SourceRunId 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'}
    Assert-Rejected {ConvertTo-GcuVerifiedRecoverySource -BytesByPath $script:sourceInputs -WorkspaceRoot $workspace}
}
Check '077 fixed old package digest is required' {
    Reset-SourceInputs
    Append-TestByte "$package/package.json"
    Reject-Source 'package_digest'
}
Check '077 capture identity remains bound after outer hashes are updated' {
    Reset-SourceInputs
    $m=Read-TestJson "$cpu/blender-open-data-manifest.json"
    $m.captureTrace.captureId='9f7f42f7-9736-4b21-a619-c7426fe8d916'
    Rebind-Manifest $m
    Reject-Source 'cpu_identity'
}
foreach($mutation in @('no_suite','extra_suite','phase','index','status','capture_complete','not_cancelled','summary',
    'worker_not_joined','worker_join_unknown','pipe_not_started','pipe_not_closed','pipe_close_unknown',
    'start_not_attempted','start_not_returned','completion_unknown','not_disposed','active','active_unknown',
    'termination_not_attempted','termination_failed','termination_unknown','counters_not_opened','counter_close_missing','counter_close_failed','counter_close_not_attempted')){
    Check "077 rebound manifest rejects $mutation" {
        Reset-SourceInputs
        $m=Read-TestJson "$cpu/blender-open-data-manifest.json";$t=$m.captureTrace;$s=$t.suites[0]
        switch($mutation){
            no_suite {$t.suites=@()}
            extra_suite {$t.suites+=@($s)}
            phase {$s.phase='scoring'}
            index {$s.index=2}
            status {$s.status='complete'}
            capture_complete {$t.status='capture_complete'}
            not_cancelled {$t.cancelled=$false}
            summary {$t.summary=@{total=1}}
            worker_not_joined {$s.workerJoined=$false}
            worker_join_unknown {$s.Remove('workerJoined')}
            pipe_not_started {$s.renderPipeStartAttempted=$false}
            pipe_not_closed {$s.renderPipeClosed=$false}
            pipe_close_unknown {$s.Remove('renderPipeClosed')}
            start_not_attempted {$s.cleanup.startAttempted=$false}
            start_not_returned {$s.cleanup.startReturned=$false}
            completion_unknown {$s.cleanup.Remove('completionObserved')}
            not_disposed {$s.cleanup.sessionDisposed=$false}
            active {$s.activeProcessCount=1}
            active_unknown {$s.Remove('activeProcessCount')}
            termination_not_attempted {$s.cleanup.terminationAttempted=$false}
            termination_failed {$s.cleanup.terminationSucceeded=$false}
            termination_unknown {$s.cleanup.Remove('terminationSucceeded')}
            counters_not_opened {$t.cleanup.countersOpenAttempted=$false}
            counter_close_missing {$t.renderTelemetry.counters.Remove('closeResult')}
            counter_close_failed {$t.renderTelemetry.counters.closeResult.ok=$false}
            counter_close_not_attempted {$t.renderTelemetry.counters.closeResult.attempted=$false}
        }
        Rebind-Manifest $m
        Reject-Source 'worker_cleanup'
    }.GetNewClosure()
}
foreach($suffix in @('suites/warmup/01/stdout.json','suites/warmup/01/stderr.txt')){
    Check "077 requires original bytes for $suffix" {
        Reset-SourceInputs
        Remove-TestInput "$cpu/$suffix"
        Reject-Source 'missing_file'
    }.GetNewClosure()
    Check "077 rejects changed bytes for $suffix" {
        Reset-SourceInputs
        Append-TestByte "$cpu/$suffix"
        Reject-Source 'manifest_file_digest'
    }.GetNewClosure()
}
foreach($mutation in @('missing','duplicate','outside','digest','size','exists','error')){
    Check "077 rebound manifest rejects suite output $mutation" {
        Reset-SourceInputs
        $m=Read-TestJson "$cpu/blender-open-data-manifest.json"
        switch($mutation){
            missing {$m.evidenceFiles=@($m.evidenceFiles|Select-Object -First 5)}
            duplicate {$m.evidenceFiles+=@($m.evidenceFiles[5])}
            outside {$m.evidenceFiles[5].path='suites/warmup/02/stderr.txt'}
            digest {$m.evidenceFiles[5].sha256='0'*64}
            size {$m.evidenceFiles[5].sizeBytes++}
            exists {$m.evidenceFiles[5].exists=$false}
            error {$m.evidenceFiles[5].error='read failed'}
        }
        Rebind-Manifest $m
        Reject-Source $(if($mutation -in @('missing','duplicate','outside')){'manifest_file_list'}else{'manifest_file_digest'})
    }.GetNewClosure()
}
Check '077 worker cannot become a completed measurement even with rebound summaries' {
    Reset-SourceInputs
    $w=Read-TestJson "$result/cpu-worker-result.json";$w.measurementCompleted=$true
    Write-TestJson "$result/cpu-worker-result.json" $w
    $c=Read-TestJson "$result/completion.json";$c.value.work.measurementCompleted=$true
    Write-TestJson "$result/completion.json" $c
    $d=Read-TestJson "$result/cpu-diagnostic.json";$d.measurementCompleted=$true
    Write-TestJson "$result/cpu-diagnostic.json" $d
    Rebind-Worker
    Reject-Source 'worker_cleanup'
}
Check '077 originals retain their exact bytes after all source checks' {
    foreach($relative in $originals.Keys){
        $expected=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($originals[$relative]))
        Assert ((Get-FileHash -LiteralPath (Join-Path $workspace $relative)).Hash -ceq $expected)
    }
}
Finish-Tests
