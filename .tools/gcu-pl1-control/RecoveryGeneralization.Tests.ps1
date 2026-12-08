#Requires -Version 7.5
. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'RecoverySource.ps1')
$workspace=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$fixtureRoot=Join-Path $workspace ('.build/s2-env/source-fixtures/'+[Guid]::NewGuid().ToString('N'))

function New-SourceFixture([int]$Version,[int]$Power=75) {
    $oldRun=if($Version -eq 3){'b996871b-cfdd-437b-8b4b-774079be2e15'}else{'6eba6d12-7037-4f37-b131-64d72b4d8ccc'}
    $run=[Guid]::NewGuid().ToString('D');$runN=$run.Replace('-','')
    $oldN=$oldRun.Replace('-','');$oldResult=".tools/gcu-pl1-control/results/$oldN"
    $request=Get-Content -LiteralPath (Join-Path $workspace "$oldResult/cpu-request.json") -Raw|ConvertFrom-Json
    $oldCapture=$request.captureId;$capture=[Guid]::NewGuid().ToString('D')
    $script:fixture=@{root=(Join-Path $fixtureRoot $runN);run=$run;bytes=@{};result=".tools/gcu-pl1-control/results/$runN";package=".tools/gcu-pl1-control/packages/$runN";cpu=('.tools/blender/results/blender-cpu-stage-'+$capture.Replace('-',''))}
    foreach($dir in @($oldResult,".tools/gcu-pl1-control/packages/$oldN",('.tools/blender/results/blender-cpu-stage-'+$oldCapture.Replace('-','')))) {
        foreach($file in Get-ChildItem -LiteralPath (Join-Path $workspace $dir) -Recurse -File) {
            $path=[IO.Path]::GetRelativePath($workspace,$file.FullName).Replace('\','/').Replace($oldN,$runN).Replace($oldCapture.Replace('-',''),$capture.Replace('-',''))
            $data=[IO.File]::ReadAllBytes($file.FullName)
            if($file.Extension -eq '.json' -or $file.Name -eq 'started.once' -or $file.Name -eq 'cpu-worker-started.once') {
                $data=[Text.Encoding]::UTF8.GetBytes([Text.Encoding]::UTF8.GetString($data).Replace($oldRun,$run).Replace($oldN,$runN).Replace($oldCapture,$capture).Replace($oldCapture.Replace('-',''),$capture.Replace('-','')))
            }
            $script:fixture.bytes[$path]=$data
        }
    }
    $r=$script:fixture.result;$p=$script:fixture.package
    $package=Fixture-Json "$p/package.json";$package.schemaVersion=$Version;$package.scope.applyPl1=$Power
    if($Version -eq 3){$package.scope.kind="cpu_gaming${Power}_monster_probe_v1"}
    if($Version -eq 1){$package.scope.load=$false;$package.scope.Remove('kind')}
    Fixture-Write "$p/package.json" $package
    $launch=Fixture-Json "$p/launch-completion.json";$launch.runPath=Join-Path $script:fixture.root $r;$launch.status='failed';Fixture-Write "$p/launch-completion.json" $launch
    $completion=Fixture-Json "$r/completion.json";$completion.value.recovery='unconfirmed';$completion.value.restoreAttempted=$false
    $completion.value.observations.Remove('Restored')
    foreach($path in @($script:fixture.bytes.Keys)) {
        if($path -like "$r/*" -and ([IO.Path]::GetFileName($path) -match '^\d{6}-(Restored|BeforeRestoreRequest)(-|\.)')){$script:fixture.bytes.Remove($path)}
    }
    if($Version -eq 1){
        $completion.value.Remove('work')
        foreach($path in @($script:fixture.bytes.Keys)){if($path -like "$r/cpu-*" -or $path -like "$($script:fixture.cpu)/*"){$script:fixture.bytes.Remove($path)}}
    }
    if($Version -eq 3 -and $Power -eq 75) {
        foreach($stage in @('Applied','BeforeRestore')) {
            $path=@($script:fixture.bytes.Keys|Where-Object {$_ -match "/\d{6}-$stage.json$"})[0]
            $record=Fixture-Json $path
            foreach($state in @($record.value.before,$record.value.after)+@($record.value.observedStates)){$state.CPU_PL1=75}
            $record.value.firmware[0]=75;$record.value.snapshot.pl1=75
            $profilePath="$r/"+$record.value.snapshot.profileFile;$profile=Fixture-Json $profilePath;$profile.CPU.PL1=75
            Fixture-Write $profilePath $profile;$record.value.snapshot.profileSha256=Fixture-Hash $profilePath
            Fixture-Write $path $record;$completion.value.observations[$stage]=$record.value
        }
        $before=Fixture-Json "$r/000002-BeforeApply.json";$before.value.PL1='75';Fixture-Write "$r/000002-BeforeApply.json" $before
    }
    Fixture-Write "$r/completion.json" $completion
    if($Version -ge 2) {
        foreach($name in @('cpu-request.json','cpu-worker-result.json','cpu-diagnostic.json')) {
            $v=Fixture-Json "$r/$name";$v.packageSha256=Fixture-Hash "$p/package.json"
            if($Version -eq 3){$v.diagnosticKind="cpu_gaming${Power}_monster_probe_v1"}
            Fixture-Write "$r/$name" $v
        }
        $m=Fixture-Json "$($script:fixture.cpu)/blender-open-data-manifest.json"
        $m.captureTrace.stageContext.requestedPowerLimitW=$Power
        if($Version -eq 3){
            $m.captureTrace.stageContext.workloadId=if($Power -eq 60){'blender-cpu-5.2.0-monster-probe-60w-5s-v1'}else{'blender-cpu-5.2.0-monster-probe-5s-v1'}
            $m.captureTrace.monsterProbe.kind="cpu_gaming${Power}_monster_probe_v1"
        }
        Fixture-Write "$($script:fixture.cpu)/blender-open-data-manifest.json" $m
    }
    Rebind-Fixture
    return $script:fixture
}
function Fixture-Json([string]$Path){[Text.Encoding]::UTF8.GetString($script:fixture.bytes[$Path])|ConvertFrom-Json -AsHashtable -DateKind String -Depth 100}
function Fixture-Write([string]$Path,$Value){$script:fixture.bytes[$Path]=[Text.Encoding]::UTF8.GetBytes(($Value|ConvertTo-Json -Depth 100))}
function Fixture-Hash([string]$Path){[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($script:fixture.bytes[$Path]))}
function Rebind-Fixture {
    $r=$script:fixture.result;$c=Fixture-Json "$r/completion.json"
    foreach($name in @($c.value.observations.Keys)) {
        $path=@($script:fixture.bytes.Keys|Where-Object {$_ -match "/\d{6}-$name.json$"})[0]
        $c.value.observations[$name]=(Fixture-Json $path).value
    }
    if($script:fixture.bytes.ContainsKey("$r/cpu-request.json")) {
        $q=Fixture-Json "$r/cpu-request.json";$q.appliedSha256=Fixture-Hash "$r/000003-Applied.json";Fixture-Write "$r/cpu-request.json" $q
        $mPath="$($script:fixture.cpu)/blender-open-data-manifest.json";$m=Fixture-Json $mPath
        $m.captureTrace.stageContext.diagnosticSource.evidenceSha256=$q.appliedSha256;Fixture-Write $mPath $m
        $w=Fixture-Json "$r/cpu-worker-result.json";$w.requestSha256=Fixture-Hash "$r/cpu-request.json";$w.manifestSha256=Fixture-Hash $mPath
        Fixture-Write "$r/cpu-worker-result.json" $w
        $s=Fixture-Json "$r/cpu-worker-started.once";$s.requestSha256=$w.requestSha256;Fixture-Write "$r/cpu-worker-started.once" $s
        $c.value.work.workerResult.sha256=Fixture-Hash "$r/cpu-worker-result.json"
    }
    Fixture-Write "$r/completion.json" $c
    $finished=@($script:fixture.bytes.Keys|Where-Object {$_ -match '/\d{6}-Finished.json$'})[0];$f=Fixture-Json $finished;$f.value=$c.value;Fixture-Write $finished $f
    if($script:fixture.bytes.ContainsKey("$r/cpu-diagnostic.json")) {
        $d=Fixture-Json "$r/cpu-diagnostic.json";$d.recovery=$c.value.recovery
        $d.files=@(foreach($path in $script:fixture.bytes.Keys|Sort-Object){if($path.StartsWith("$r/") -and [IO.Path]::GetFileName($path) -notin @('cpu-diagnostic.json','cpu-worker-started.once','cpu-stdout.log','cpu-stderr.log')){@{path=$path;sha256=(Fixture-Hash $path)}}})
        Fixture-Write "$r/cpu-diagnostic.json" $d
    }
}
function Read-Fixture {ConvertTo-GcuVerifiedRecoverySource -BytesByPath $script:fixture.bytes -WorkspaceRoot $script:fixture.root -SourceRunId $script:fixture.run}
foreach($case in @(@(1,75),@(2,75),@(3,75),@(3,60))) {
    Check "arbitrary run schema $($case[0]) power $($case[1]) binds all source bytes" {
        $null=New-SourceFixture $case[0] $case[1];$source=Read-Fixture
        Assert ($source.runId -ceq $script:fixture.run -and $source.appliedPl1 -eq $case[1] -and $source.baselinePl1 -eq 80)
        Assert ($source.files.Count -eq $script:fixture.bytes.Count)
        foreach($path in $script:fixture.bytes.Keys){$target=Join-Path $script:fixture.root $path;[void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target));[IO.File]::WriteAllBytes($target,$script:fixture.bytes[$path])}
        $script:GcuRecoverySourceWorkspace=$script:fixture.root
        $disk=Read-GcuRecoverySource -SourceRunId $script:fixture.run
        Assert ($disk.files.Count -eq $source.files.Count -and $disk.appliedPl1 -eq $case[1])
    }
}
foreach($fault in @('no_apply','restore_attempted','already_restored','already_original','open','incomplete','status','before_apply','scope_power','kind','baseline_firmware','applied_firmware','extra_state','stage_run','missing_stage','missing_snapshot','missing_worker','worker_cleanup','capture_cleanup','manifest_power','manifest_kind','outside','extra_file')) {
    Check "generic60 refuses $fault even when outer hashes agree" {
        $null=New-SourceFixture 3 60;$r=$script:fixture.result;$p=$script:fixture.package
        $c=Fixture-Json "$r/completion.json"
        switch($fault) {
            no_apply {$c.value.applyAttempted=$false}
            restore_attempted {$c.value.restoreAttempted=$true}
            already_restored {$c.value.recovery='observed_original'}
            already_original {$c.value.recovery='observed_original_without_restore'}
            open {$c.value.closed=$false}
            incomplete {$c.value.evidenceComplete=$false}
            status {$c.value.status='rejected'}
            before_apply {$v=Fixture-Json "$r/000002-BeforeApply.json";$v.value.PL1='75';Fixture-Write "$r/000002-BeforeApply.json" $v}
            scope_power {$v=Fixture-Json "$p/package.json";$v.scope.applyPl1=75;Fixture-Write "$p/package.json" $v}
            kind {$v=Fixture-Json "$p/package.json";$v.scope.kind='cpu_gaming75_monster_probe_v1';Fixture-Write "$p/package.json" $v}
            baseline_firmware {$v=Fixture-Json "$r/000001-Baseline.json";$v.value.firmware[0]=75;Fixture-Write "$r/000001-Baseline.json" $v}
            applied_firmware {$v=Fixture-Json "$r/000003-Applied.json";$v.value.firmware[0]=75;Fixture-Write "$r/000003-Applied.json" $v}
            extra_state {$v=Fixture-Json "$r/000003-Applied.json";$v.value.observedStates[0].CPU_PL1=75;Fixture-Write "$r/000003-Applied.json" $v}
            stage_run {$v=Fixture-Json "$r/000003-Applied.json";$v.runId=[Guid]::NewGuid().ToString('D');Fixture-Write "$r/000003-Applied.json" $v}
            worker_cleanup {$v=Fixture-Json "$r/cpu-worker-result.json";$v.cleanupConfirmed=$false;Fixture-Write "$r/cpu-worker-result.json" $v}
            capture_cleanup {$mp="$($script:fixture.cpu)/blender-open-data-manifest.json";$v=Fixture-Json $mp;$v.captureTrace.cleanup.captureReturned=$false;Fixture-Write $mp $v}
            manifest_power {$mp="$($script:fixture.cpu)/blender-open-data-manifest.json";$v=Fixture-Json $mp;$v.captureTrace.stageContext.requestedPowerLimitW=75;Fixture-Write $mp $v}
            manifest_kind {$mp="$($script:fixture.cpu)/blender-open-data-manifest.json";$v=Fixture-Json $mp;$v.captureTrace.stageContext.diagnosticSource.kind='cpu_gaming75_monster_probe_v1';Fixture-Write $mp $v}
        }
        Fixture-Write "$r/completion.json" $c;Rebind-Fixture
        switch($fault) {
            missing_stage {$script:fixture.bytes.Remove("$r/000003-Applied.json")}
            missing_snapshot {$script:fixture.bytes.Remove("$r/000003-Applied-0002-profile.bin")}
            missing_worker {$script:fixture.bytes.Remove("$r/cpu-worker-result.json")}
            outside {$script:fixture.bytes['../outside.json']=[byte[]]@(123,125)}
            extra_file {$script:fixture.bytes['.tools/unrelated.json']=[byte[]]@(123,125)}
        }
        Assert-Rejected {Read-Fixture}
    }
}
foreach($id in @('bdeca850','47369933','b996871b')) {
    Check "real $id is ineligible without changing originals" {
        $script:GcuRecoverySourceWorkspace=$workspace
        $directory=Get-ChildItem -LiteralPath (Join-Path $workspace '.tools/gcu-pl1-control/packages') -Directory|Where-Object Name -like "$id*"
        Assert ($null -ne $directory)
        Assert-Rejected {Read-GcuRecoverySource -SourceRunId ([Guid]::ParseExact($directory.Name,'N'))}
    }
}
Check 'generic60 accepts recorded presend and wait observations with nonfixed sequence numbers' {
    $null=New-SourceFixture 3 60;$r=$script:fixture.result
    $c=Fixture-Json "$r/completion.json"
    foreach($entry in @(@('ApplyIdentity','Baseline',9),@('ApplyPending0','Baseline',10),@('RestoreIdentity','Applied',11),@('RestorePending0','Applied',12),@('Wait0','Applied',13))){
        $record=@{runId=$script:fixture.run;stage=$entry[0];value=$c.value.observations[$entry[1]]}
        Fixture-Write ("$r/{0:D6}-{1}.json" -f $entry[2],$entry[0]) $record
        $c.value.observations[$entry[0]]=$record.value
    }
    Fixture-Write "$r/completion.json" $c;Rebind-Fixture
    $source=Read-Fixture
    Assert ($source.appliedPl1 -eq 60 -and $source.files.Count -eq $script:fixture.bytes.Count)
}
foreach($fault in @('missing','changed','outside')){
    Check "generic60 verifies optional BeforeRestore snapshot $fault" {
        $null=New-SourceFixture 3 60;$r=$script:fixture.result
        $path="$r/000004-BeforeRestore-0003-profile.bin"
        switch($fault){
            missing {$script:fixture.bytes.Remove($path)}
            changed {$script:fixture.bytes[$path]=[byte[]]($script:fixture.bytes[$path]+32)}
            outside {$v=Fixture-Json "$r/000004-BeforeRestore.json";$v.value.snapshot.profileFile='../outside.bin';Fixture-Write "$r/000004-BeforeRestore.json" $v}
        }
        Rebind-Fixture
        Assert-Rejected {Read-Fixture}
    }
}
Check 'empty Guid is refused at the source boundary' {Assert-Rejected {Read-GcuRecoverySource -SourceRunId ([Guid]::Empty)}}
foreach($binding in @(@('6eba6d12-7037-4f37-b131-64d72b4d8ccc','c4e156b010174529a800b9d9a0107f3a'),@('077ce1b9-3a45-41c6-ab57-8522815742b7','7376436fc643461d94a77a0a896e1809'))){
    Check "legacy $($binding[1]) retains exact source paths order and digests" {
        $script:GcuRecoverySourceWorkspace=$workspace
        $source=Read-GcuRecoverySource -SourceRunId $binding[0]
        $old=Get-Content -LiteralPath (Join-Path $workspace ('.tools/gcu-pl1-control/recovery-checks/'+$binding[1]+'/source.json')) -Raw|ConvertFrom-Json
        Assert ($source.files.Count -eq $old.files.Count)
        for($i=0;$i -lt $source.files.Count;$i++){
            Assert ($source.files[$i].path -ceq $old.files[$i].path.Replace('\','/') -and $source.files[$i].sha256 -ceq $old.files[$i].sha256)
        }
    }
}
Finish-Tests
