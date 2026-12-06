. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'SessionRunner.ps1')
. (Join-Path $PSScriptRoot 'ProtocolTestSupport.ps1')
. (Join-Path $PSScriptRoot 'CpuWork.ps1')
. (Join-Path $PSScriptRoot 'CpuPackage.ps1')
$script:GcuEvidenceResults=Join-Path $PSScriptRoot ('evidence/monster-flow-'+[Guid]::NewGuid().ToString('N'))
Check 'monster request and native worker flag stay separate from seven suites' {
    $run=New-GcuEvidenceRun ([Guid]::NewGuid());$applied=Join-Path $run.path '000003-Applied.json'
    Write-GcuEvidenceFile $applied (Bytes (@{runId=$run.runId;stage='Applied'}|ConvertTo-Json))
    $worker=New-GcuCpuWorker -Run $run -Executable (Join-Path $run.path 'fake.dll') -PackageSha256 ('A'*64) -AppliedPath $applied -InputKind offline_simulation -MonsterProbe
    $request=Get-Content -LiteralPath $worker.requestPath -Raw|ConvertFrom-Json
    Assert ($request.schemaVersion -eq 2 -and $request.diagnosticKind -ceq 'cpu_gaming75_monster_probe_v1' -and @($request.PSObject.Properties).Count -eq 9)
    Assert ($worker.captureFlag -ceq '--capture-gcu-monster-probe' -and $request.parentPid -eq $PID -and $null -eq $worker.process)
    Assert ($request.appliedSha256 -ceq (Get-FileHash $applied).Hash)
}
Check 'probe budget stop retains usable data but restores only after confirmed cleanup' {
    foreach($clean in @($true,$false)){
        $script:clean=$clean;$script:events=[Collections.Generic.List[string]]::new()
        $run=Invoke-GcuSessionRun -Transport (Fake-Transport @{}) -RunId ([Guid]::NewGuid()) -ClientId 'offline' -Username 'offline' -Password 'offline' -InputKind offline_simulation `
            -ReadIdentity {'synthetic'} -ReadSnapshot {Snapshot $script:peer.pl1} -ReadFirmware {@{values=@($script:peer.pl1,80,165);closed=$true}} `
            -CpuWork {param($session,$evidence,$accept,$previous)
                $worker=@{Start={$script:events.Add('start')};Exited={$true};Stop={};Pause={};Close={$script:events.Add('close')}
                    ReadResult={$script:events.Add('result');@{schemaVersion=2;measurementCompleted=$false;cancelled=$true;cleanupConfirmed=$script:clean;errors=@();cleanupErrors=@();workerResult=$null;diagnosticUsable=$true;stopReason='begin_budget'}}}
                Invoke-GcuCpuWork -Worker $worker -Pump {} -ObserveDuringWork {$true} -Cancelled {$false}
            }
        Complete-GcuCpuDiagnostic -Run $run -PackageSha256 ('A'*64) -MonsterProbe
        $summary=Get-Content -LiteralPath (Join-Path $run.path 'cpu-diagnostic.json') -Raw|ConvertFrom-Json
        $completion=Get-Content -LiteralPath (Join-Path $run.path 'completion.json') -Raw|ConvertFrom-Json -Depth 60
        Assert ($summary.schemaVersion -eq 2 -and $summary.diagnosticUsable -and -not $summary.measurementCompleted -and $summary.stopReason -ceq 'begin_budget')
        Assert ($completion.value.work.diagnosticUsable -and $completion.value.work.stopReason -ceq 'begin_budget')
        Assert (($script:events -join ',') -ceq 'start,result,close')
        Assert ($run.result.restoreAttempted -eq $clean)
        Assert ($script:peer.pl1 -eq $(if($clean){80}else{75}))
        Assert ($run.result.status -ceq $(if($clean){'cancelled'}else{'failed'}))
    }
}
Check 'probe worker cannot claim score or change diagnostic kind' {
    $run=New-GcuEvidenceRun ([Guid]::NewGuid())
    $request=@{schemaVersion=2;diagnosticKind='cpu_gaming75_monster_probe_v1';runId=$run.runId;captureId=[Guid]::NewGuid().ToString('D');packageSha256=('A'*64);inputKind='offline_simulation'}
    foreach($fault in @('none','score','kind')){
        $value=@{schemaVersion=2;diagnosticKind=$request.diagnosticKind;runId=$request.runId;captureId=$request.captureId;packageSha256=$request.packageSha256;requestSha256=('B'*64);inputKind=$request.inputKind;
            measurementCompleted=$false;diagnosticUsable=$false;stopReason=$null;cancelled=$false;cleanupConfirmed=$true;errors=@();cleanupErrors=@();manifestPath=$null;manifestSha256=$null}
        if($fault -eq 'score'){$value.measurementCompleted=$true};if($fault -eq 'kind'){$value.diagnosticKind='cpu_gaming75_4w3s'}
        $path=Join-Path $run.path ($fault+'-worker.json');Write-GcuEvidenceFile $path (Bytes ($value|ConvertTo-Json))
        if($fault -eq 'none'){Assert (-not (Read-GcuCpuWorkerResult $path $request ('B'*64)).measurementCompleted)}
        else{Assert-Rejected {Read-GcuCpuWorkerResult $path $request ('B'*64)}}
    }
}
Check 'probe manifest CLI binding preserves expected partial capture without accepting malformed source' {
    $savedWorkspace=$script:GcuEvidenceWorkspace
    try{
        $script:GcuEvidenceWorkspace=Join-Path $script:GcuEvidenceResults 'manifest-workspace'
        $id=[Guid]::NewGuid();$capture=[Guid]::NewGuid();$applied='applied.json'
        $relative='.tools/blender/results/blender-cpu-stage-'+$capture.ToString('N')+'/blender-open-data-manifest.json'
        $manifestPath=Join-Path $script:GcuEvidenceWorkspace $relative;[void][IO.Directory]::CreateDirectory((Split-Path $manifestPath))
        $stage=@{runId=$id.ToString('D');stage='diagnostic';measurementIndex=1;mode='gaming';requestedPowerLimitW=75;formalEligible=$false;controlVerified=$false;actualAverageClockMHz=$null;
            workloadId='blender-cpu-5.2.0-monster-probe-5s-v1';diagnosticSource=@{kind='gcu_service_diagnostic';runId=$id.ToString('D');evidenceRelativePath=$applied;evidenceSha256='C'*64}}
        $request=@{schemaVersion=2;diagnosticKind='cpu_gaming75_monster_probe_v1';runId=$id.ToString('D');captureId=$capture.ToString('D');packageSha256='A'*64;inputKind='offline_simulation';appliedPath=$applied;appliedSha256='C'*64}
        foreach($fault in @('none','kind','cleanup','hash')){
            $probe=@{kind=$request.diagnosticKind;afterBeginMilliseconds=5000;totalMilliseconds=20000;energyIntervalMilliseconds=250;loadStartedTimestamp=$null;beginReceivedTimestamp=$null;stopRequestedTimestamp=$null;workloadExitedTimestamp=$null;stopReason=$null;energySamplingStarted=$false;energySamplingJoined=$false;energyReaderReleased=$false;energySamples=@()}
            if($fault -eq 'kind'){$probe.kind='other'}
            if($fault -eq 'cleanup'){$probe.energySamplingStarted=$true}
            $m=@{schemaVersion=1;captureTrace=@{captureId=$capture.ToString('D');stageContext=$stage;summary=$null;timestampFrequency=1000;suites=@();monsterProbe=$probe}}
            [IO.File]::WriteAllText($manifestPath,($m|ConvertTo-Json -Depth 30))
            $value=@{schemaVersion=2;diagnosticKind=$request.diagnosticKind;runId=$request.runId;captureId=$request.captureId;requestSha256='B'*64;packageSha256='A'*64;inputKind='offline_simulation';measurementCompleted=$false;diagnosticUsable=$false;stopReason=$null;cancelled=$false;cleanupConfirmed=$true;errors=@();cleanupErrors=@();manifestPath=$relative;manifestSha256=$(if($fault -eq 'hash'){'D'*64}else{(Get-FileHash $manifestPath).Hash})}
            $path=Join-Path $script:GcuEvidenceWorkspace ($fault+'.json');Write-GcuEvidenceFile $path (Bytes ($value|ConvertTo-Json -Depth 10))
            $reader=Join-Path $savedWorkspace '.build/gmp/bin/CpuCalibration/Release/net10.0/CpuCalibration.dll'
            if($fault -eq 'none'){$r=Read-GcuCpuWorkerResult $path $request ('B'*64) -Executable $reader;Assert ($r.cleanupConfirmed -and -not $r.measurementCompleted -and $r.errors.Count -eq 0)}
            else{Assert-Rejected {Read-GcuCpuWorkerResult $path $request ('B'*64) -Executable $reader}}
        }
    }finally{$script:GcuEvidenceWorkspace=$savedWorkspace}
}
Finish-Tests
