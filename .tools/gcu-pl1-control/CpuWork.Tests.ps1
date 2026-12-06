. (Join-Path $PSScriptRoot 'TestSupport.ps1')
$source=Join-Path $PSScriptRoot 'CpuWork.ps1';if(Test-Path $source){. $source}
function Work-Run([string]$Mode){
    $script:w=@{ticks=0;stop=0;disposed=0;mode=$Mode;events=[Collections.Generic.List[string]]::new()}
    $worker=@{
        Start={$script:w.events.Add('start')}
        Exited={$script:w.ticks -ge 3}
        Stop={$script:w.stop++;$script:w.events.Add('stop')}
        ReadResult={$script:w.events.Add('result');[pscustomobject]@{measurementCompleted=($script:w.mode -eq 'normal');cancelled=($script:w.mode -eq 'cancel');cleanupConfirmed=($script:w.mode -ne 'unclean');errors=@();cleanupErrors=@();workerResult='synthetic'}}
        Close={$script:w.disposed++;$script:w.events.Add('close')}
        Pause={$script:w.ticks++}
    }
    if($Mode -eq 'start'){$worker.Start={throw 'unknown start'};$worker.Exited={throw 'no process handle'}}
    if($Mode -eq 'start-after-launch'){$worker.Start={throw 'post launch failure'}}
    $pump={$script:w.ticks++;$script:w.events.Add('pump');if($script:w.mode -eq 'socket'){throw 'lost connection'};[pscustomobject]@{valid=$true}}
    $accept={param($item)$script:w.mode -ne 'conflict'}
    $cancel={$script:w.mode -eq 'cancel' -and $script:w.ticks -ge 1}
    Invoke-GcuCpuWork -Worker $worker -Pump $pump -ObserveDuringWork $accept -Cancelled $cancel
}
Check 'normal worker keeps pumping until exited' {$r=Work-Run normal;Assert ($r.started -and $r.settled -and $r.cleanupConfirmed -and $r.measurementCompleted);Assert ($script:w.ticks -eq 3 -and $script:w.stop -eq 0)}
Check 'cancel requests one stop then drains' {$r=Work-Run cancel;Assert ($r.cancelled -and $r.settled);Assert ($script:w.stop -eq 1 -and $script:w.ticks -eq 3)}
Check 'conflict requests stop and preserves cleanup result' {$r=Work-Run conflict;Assert ($script:w.stop -eq 1 -and $r.cleanupConfirmed -and -not $r.measurementCompleted)}
Check 'socket failure stops and drains without further pump' {$r=Work-Run socket;Assert ($script:w.stop -eq 1 -and $r.settled -and $r.errors.Count -gt 0);Assert (@($script:w.events|Where-Object {$_ -eq 'pump'}).Count -eq 1)}
Check 'uncertain start cannot claim settlement' {$r=Work-Run start;Assert (-not $r.settled -and -not $r.cleanupConfirmed -and -not $r.measurementCompleted);Assert ($script:w.stop -eq 1)}
Check 'exit does not invent cleanup' {$r=Work-Run unclean;Assert ($r.settled -and -not $r.cleanupConfirmed)}
Check 'start error with known child still stops and waits for cleanup' {$r=Work-Run start-after-launch;Assert ($r.settled -and $r.cleanupConfirmed -and -not $r.measurementCompleted);Assert ($script:w.stop -eq 1 -and $script:w.ticks -eq 3)}
. (Join-Path $PSScriptRoot 'RunEvidence.ps1')
$script:manifestReader=Join-Path $script:GcuEvidenceWorkspace '.build/gci/bin/CpuCalibration/Release/net10.0/CpuCalibration.dll'
$script:GcuEvidenceResults=Join-Path $PSScriptRoot ('evidence/cpuwork-'+[Guid]::NewGuid().ToString('N'))
Check 'worker result rejects cross run and request digest' {
    $run=New-GcuEvidenceRun ([Guid]::NewGuid());$path=Join-Path $run.path 'synthetic-worker.json'
    $request=@{runId=$run.runId;captureId=[Guid]::NewGuid().ToString('D');packageSha256=('B'*64);inputKind='field_diagnostic'}
    $value=@{schemaVersion=1;runId=$request.runId;captureId=$request.captureId;requestSha256=('A'*64);packageSha256=$request.packageSha256;inputKind=$request.inputKind;measurementCompleted=$false;cancelled=$true;cleanupConfirmed=$true;errors=@();cleanupErrors=@();manifestPath=$null;manifestSha256=$null}
    Write-GcuEvidenceFile $path (Bytes ($value|ConvertTo-Json))
    $result=Read-GcuCpuWorkerResult $path $request ('A'*64)
    Assert $result.cleanupConfirmed
    Assert-Rejected {Read-GcuCpuWorkerResult $path $request ('B'*64)}
    $request.runId=[Guid]::NewGuid().ToString('D')
    Assert-Rejected {Read-GcuCpuWorkerResult $path $request ('A'*64)}
}
Check 'empty manifest withdraws measurement while preserving matching worker cleanup' {
    $previousRoot=$script:GcuEvidenceWorkspace
    try{
        $script:GcuEvidenceWorkspace=Join-Path $script:GcuEvidenceResults 'fixture-workspace'
        $capture=[Guid]::NewGuid();$relative='.tools/blender/results/blender-cpu-stage-'+$capture.ToString('N')+'/blender-open-data-manifest.json'
        $manifest=Join-Path $script:GcuEvidenceWorkspace $relative
        [void][IO.Directory]::CreateDirectory((Split-Path $manifest));[IO.File]::WriteAllText($manifest,'{}')
        $request=@{runId=[Guid]::NewGuid().ToString('D');captureId=$capture.ToString('D');packageSha256=('B'*64);inputKind='field_diagnostic'}
        $resultPath=Join-Path $script:GcuEvidenceWorkspace 'worker.json'
        $value=@{schemaVersion=1;runId=$request.runId;captureId=$request.captureId;requestSha256=('A'*64);packageSha256=$request.packageSha256;inputKind=$request.inputKind;measurementCompleted=$true;cancelled=$false;cleanupConfirmed=$true;errors=@();cleanupErrors=@();manifestPath=$relative;manifestSha256=(Get-FileHash $manifest).Hash}
        Write-GcuEvidenceFile $resultPath (Bytes ($value|ConvertTo-Json))
        $r=Read-GcuCpuWorkerResult $resultPath $request ('A'*64) -Executable $script:manifestReader
        Assert (-not $r.measurementCompleted -and $r.cleanupConfirmed -and $r.errors.Count -gt 0)
    }finally{$script:GcuEvidenceWorkspace=$previousRoot}
}
Check 'worker package and input source mismatch cannot contribute cleanup' {
    foreach($field in @('runId','captureId','requestSha256','packageSha256','inputKind')){
        foreach($missing in @($false,$true)){
            $run=New-GcuEvidenceRun ([Guid]::NewGuid());$path=Join-Path $run.path 'worker.json'
            $request=@{runId=$run.runId;captureId=[Guid]::NewGuid().ToString('D');packageSha256=('B'*64);inputKind='field_diagnostic'}
            $value=@{schemaVersion=1;runId=$request.runId;captureId=$request.captureId;requestSha256=('A'*64);packageSha256=$request.packageSha256;inputKind=$request.inputKind;measurementCompleted=$false;cancelled=$true;cleanupConfirmed=$true;errors=@();cleanupErrors=@();manifestPath=$null;manifestSha256=$null}
            if($missing){$value.Remove($field)}else{$value[$field]='wrong'}
            Write-GcuEvidenceFile $path (Bytes ($value|ConvertTo-Json))
            Assert-Rejected {Read-GcuCpuWorkerResult $path $request ('A'*64)}
        }
    }
}
Check 'missing manifest does not turn matching cleanup into failure' {
    foreach($missing in @($false,$true)){
        $run=New-GcuEvidenceRun ([Guid]::NewGuid());$path=Join-Path $run.path 'worker.json'
        $request=@{runId=$run.runId;captureId=[Guid]::NewGuid().ToString('D');packageSha256=('B'*64);inputKind='field_diagnostic'}
        $manifest=if($missing){'.tools/blender/results/blender-cpu-stage-'+([Guid]$request.captureId).ToString('N')+'/blender-open-data-manifest.json'}else{$null}
        $value=@{schemaVersion=1;runId=$request.runId;captureId=$request.captureId;requestSha256=('A'*64);packageSha256=$request.packageSha256;inputKind=$request.inputKind;measurementCompleted=$true;cancelled=$false;cleanupConfirmed=$true;errors=@();cleanupErrors=@();manifestPath=$manifest;manifestSha256=('C'*64)}
        Write-GcuEvidenceFile $path (Bytes ($value|ConvertTo-Json))
        $r=Read-GcuCpuWorkerResult $path $request ('A'*64)
        Assert (-not $r.measurementCompleted -and $r.cleanupConfirmed -and $r.errors.Count -gt 0)
    }
}
Check 'production manifest reader accepts complete shape and rejects incomplete or mismatched source' {
    $previousRoot=$script:GcuEvidenceWorkspace
    try {
        $script:GcuEvidenceWorkspace=Join-Path $script:GcuEvidenceResults 'complete-fixture'
        $capture=[Guid]::NewGuid();$relative='.tools/blender/results/blender-cpu-stage-'+$capture.ToString('N')+'/blender-open-data-manifest.json'
        $manifest=Join-Path $script:GcuEvidenceWorkspace $relative
        [void][IO.Directory]::CreateDirectory((Split-Path $manifest))
        $request=@{runId=[Guid]::NewGuid().ToString('D');captureId=$capture.ToString('D');packageSha256=('B'*64);inputKind='field_diagnostic';appliedPath='applied.json';appliedSha256=('C'*64)}
        $stage=@{runId=$request.runId;mode='gaming';requestedPowerLimitW=75;stage='scan';measurementIndex=1;
            settingsEvidence=$null;scoreClock=$true;workloadId='blender-cpu-5.2.0-three-scenes-4w3s-score-clock-v1';profileLabel='游戏';
            controlVerified=$false;formalEligible=$false;actualAverageClockMHz=$null;
            diagnosticSource=@{kind='gcu_service_diagnostic';runId=$request.runId;evidenceRelativePath=$request.appliedPath;evidenceSha256=$request.appliedSha256}}
        $range=@{meanSamplesPerMinute=1;minimumSamplesPerMinute=1;maximumSamplesPerMinute=1;rangeSamplesPerMinute=0}
        $suites=@(0..6|ForEach-Object {@{phase=$(if($_ -lt 4){'warmup'}else{'scoring'});index=$(if($_ -lt 4){$_+1}else{$_-3});confirmedProfile='游戏';status='complete';exitCode=0;activeProcessCount=0;error=$null;
            totalSamplesPerMinute=3;averagePackagePowerW=50;scenes=@('monster','junkshop','classroom'|ForEach-Object {@{scene=$_;deviceType='CPU';blenderVersion='5.2.0';samplesPerMinute=1}})}})
        $data=@{schemaVersion=1;captureTrace=@{captureId=$request.captureId;stageContext=$stage;confirmedProfile='游戏';status='capture_completed';cancelled=$false;errors=@();suites=$suites;
            summary=@{sceneScores=@{monster=$range;junkshop=$range;classroom=$range};suiteTotals=@{meanSamplesPerMinute=3;minimumSamplesPerMinute=3;maximumSamplesPerMinute=3;rangeSamplesPerMinute=0}}}}
        $json=$data|ConvertTo-Json -Depth 30
        foreach($problem in @('none','partial','empty','source','run','capture','applied','appliedHash','hash')){
            $data=$json|ConvertFrom-Json -Depth 30 -AsHashtable
            if($problem -eq 'partial'){$data.captureTrace.suites=@($data.captureTrace.suites|Select-Object -First 6)}
            if($problem -eq 'empty'){$data=@{}}
            if($problem -eq 'source'){$data.captureTrace.stageContext.diagnosticSource.kind='official_window'}
            if($problem -eq 'run'){$data.captureTrace.stageContext.runId=[Guid]::NewGuid().ToString('D')}
            if($problem -eq 'capture'){$data.captureTrace.captureId=[Guid]::NewGuid().ToString('D')}
            if($problem -eq 'applied'){$data.captureTrace.stageContext.diagnosticSource.evidenceRelativePath='other.json'}
            if($problem -eq 'appliedHash'){$data.captureTrace.stageContext.diagnosticSource.evidenceSha256='D'*64}
            [IO.File]::WriteAllText($manifest,($data|ConvertTo-Json -Depth 30))
            $path=Join-Path $script:GcuEvidenceWorkspace ($problem+'-worker.json')
            $value=@{schemaVersion=1;runId=$request.runId;captureId=$request.captureId;requestSha256=('A'*64);packageSha256=$request.packageSha256;inputKind=$request.inputKind;measurementCompleted=$true;cancelled=$false;cleanupConfirmed=$true;errors=@();cleanupErrors=@();manifestPath=$relative;manifestSha256=$(if($problem -eq 'hash'){'D'*64}else{(Get-FileHash $manifest).Hash})}
            Write-GcuEvidenceFile $path (Bytes ($value|ConvertTo-Json))
            if($problem -in @('source','run','capture','applied','appliedHash')){
                Assert-Rejected {Read-GcuCpuWorkerResult $path $request ('A'*64) -Executable $script:manifestReader}
            }else{
                $r=Read-GcuCpuWorkerResult $path $request ('A'*64) -Executable $script:manifestReader
                Assert ($r.cleanupConfirmed -and $r.measurementCompleted -eq ($problem -eq 'none'))
                Assert (($r.errors.Count -eq 0) -eq ($problem -eq 'none'))
            }
        }
    }finally{$script:GcuEvidenceWorkspace=$previousRoot}
}
Finish-Tests

