. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'CpuPackage.ps1')
. (Join-Path $PSScriptRoot 'CpuWork.ps1')
$script:GcuEvidenceWorkspace=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot ('../gcu-full-cpu-implementation-20261211/fixtures/worker-'+[Guid]::NewGuid().ToString('N'))))
$script:GcuEvidenceResults=Join-Path $script:GcuEvidenceWorkspace 'results'
[void][IO.Directory]::CreateDirectory($script:GcuEvidenceWorkspace)
Check 'new full worker request and summary bind schema3 kind and power without starting a process' {
    foreach($power in 60,75){
        $id=[Guid]::NewGuid();$dir=[IO.Directory]::CreateDirectory((Join-Path $script:GcuEvidenceResults $id.ToString('N'))).FullName
        [IO.File]::WriteAllText((Join-Path $dir 'started.once'),$id.ToString('D'))
        $applied=Join-Path $dir '000003-Applied.json';[IO.File]::WriteAllText($applied,(@{runId=$id.ToString('D');stage='Applied';value=@{before=@{CPU_PL1=$power}}}|ConvertTo-Json -Depth 6))
        $exe=Join-Path $script:GcuEvidenceWorkspace 'fixture.dll';[IO.File]::WriteAllText($exe,'not executable')
        $run=@{runId=$id.ToString('D');path=$dir;result=@{inputKind='offline_simulation';status='failed';recovery='observed_original';closed=$true;evidenceComplete=$true;work=$null}}
        $worker=New-GcuCpuWorker -Run $run -Executable $exe -PackageSha256 ('A'*64) -AppliedPath $applied -InputKind offline_simulation -FullMeasurement -Gaming60:($power -eq 60)
        Assert ($worker.request.schemaVersion -eq 3 -and $worker.request.measurementKind -ceq "cpu_gaming${power}_4w3s_v1")
        Assert ($worker.captureFlag -ceq '--capture-gcu-full-cpu' -and $null -eq $worker.process -and $null -eq $worker.stopEvent)
        Complete-GcuCpuDiagnostic -Run $run -PackageSha256 ('A'*64) -FullMeasurement -Gaming60:($power -eq 60)
        $summary=Get-Content -LiteralPath (Join-Path $dir 'cpu-diagnostic.json') -Raw|ConvertFrom-Json
        Assert ($summary.schemaVersion -eq 3 -and $summary.measurementKind -ceq $worker.request.measurementKind -and -not $summary.measurementCompleted)
    }
}
Check 'worker result uses explicit full kind and cannot borrow legacy schema or another power' {
    $request=@{schemaVersion=3;runId=[Guid]::NewGuid().ToString('D');captureId=[Guid]::NewGuid().ToString('D');packageSha256='A'*64;inputKind='offline_simulation';measurementKind='cpu_gaming60_4w3s_v1'}
    foreach($fault in 'none','legacy','kind'){
        $value=@{schemaVersion=3;runId=$request.runId;captureId=$request.captureId;packageSha256=$request.packageSha256;inputKind=$request.inputKind;
            measurementKind=$request.measurementKind;requestSha256='B'*64;measurementCompleted=$false;cancelled=$false;cleanupConfirmed=$true;errors=@();cleanupErrors=@();manifestPath=$null;manifestSha256=$null}
        if($fault -eq 'legacy'){$value.schemaVersion=1};if($fault -eq 'kind'){$value.measurementKind='cpu_gaming75_4w3s_v1'}
        $path=Join-Path $script:GcuEvidenceWorkspace ($fault+'.json');[IO.File]::WriteAllText($path,($value|ConvertTo-Json))
        if($fault -eq 'none'){Assert ((Read-GcuCpuWorkerResult $path $request ('B'*64)).schemaVersion -eq 3)}
        else{Assert-Rejected {Read-GcuCpuWorkerResult $path $request ('B'*64)}}
    }
}
Finish-Tests
