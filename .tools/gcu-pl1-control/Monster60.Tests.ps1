. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'CpuPackage.ps1')
. (Join-Path $PSScriptRoot 'CpuWork.ps1')
. (Join-Path $PSScriptRoot 'Start-GcuMonsterProbe.ps1')
$script:testRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot ('../gcu-monster-60w-implementation-20261206/ps/fixtures-'+[Guid]::NewGuid().ToString('N'))))
$script:realDotnet=Join-Path $script:GcuEvidenceWorkspace '.tools/dotnet/dotnet.exe'
function Get-GcuCpuPackageFiles { [pscustomobject]@{path='fixture.dll';sha256=(Get-FileHash -LiteralPath (Join-Path $script:GcuEvidenceWorkspace 'fixture.dll')).Hash} }
function New-60Fixture {
    $script:GcuEvidenceWorkspace=Join-Path $script:testRoot ([Guid]::NewGuid().ToString('N'))
    $script:GcuCpuPackageRoot=Join-Path $script:GcuEvidenceWorkspace 'packages'
    $script:GcuEvidenceResults=Join-Path $script:GcuEvidenceWorkspace 'results'
    $script:GcuCpuAppBaselinePath=Join-Path $script:GcuEvidenceWorkspace 'app-input-baseline.json'
    $script:GcuMonsterBaselinePath=Join-Path $script:GcuEvidenceWorkspace 'monster-input-baseline.json'
    $script:GcuMonster60BaselinePath=Join-Path $script:GcuEvidenceWorkspace 'monster60-input-baseline.json'
    [void][IO.Directory]::CreateDirectory($script:GcuEvidenceWorkspace)
    [IO.File]::WriteAllText((Join-Path $script:GcuEvidenceWorkspace 'fixture.dll'),'not executable')
    $b=New-GcuCpuPackage -MonsterProbe -Gaming60
    $c=New-GcuCpuPackage -MonsterProbe -Gaming60
    $m=Get-Content -LiteralPath $c.path -Raw|ConvertFrom-Json
    if($m.scope.kind -cne 'cpu_gaming60_monster_probe_v1' -or $m.scope.applyPl1 -ne 60){throw 'Expected fixed60 package; selected scope is still75.'}
    [IO.File]::WriteAllText($script:GcuMonster60BaselinePath,(@{schemaVersion=1;packageId=$b.packageId;sha256=$b.sha256}|ConvertTo-Json))
    return @{baseline=$b;candidate=$c}
}
Check 'Monster60ScopeSelectsOnlyFixed60AndRetainsBudgets' {
    $s=Get-GcuMonsterScope -Gaming60
    Assert ($s.kind -ceq 'cpu_gaming60_monster_probe_v1' -and $s.applyPl1 -eq 60 -and $s.restorePl1 -eq 80)
    Assert (($s.scenes -join ',') -ceq 'monster' -and $s.outerSuites -eq 1 -and $s.internalWarmups -eq 1 -and $s.fullAttempts -eq 1)
    Assert ($s.afterBeginMilliseconds -eq 5000 -and $s.totalMilliseconds -eq 20000 -and $s.energyIntervalMilliseconds -eq 250)
    Assert ($s.maximumStartingTemperatureCelsius -eq 80 -and $s.instantStopTemperatureCelsius -eq 95 -and $s.sustainedTemperatureCelsius -eq 90)
    Assert ((Get-GcuMonsterScope).kind -ceq 'cpu_gaming75_monster_probe_v1' -and (Get-GcuMonsterScope).applyPl1 -eq 75)
}
Check 'Monster60PackageAndBaselineRoundTripWithoutLaunch' {
    $f=New-60Fixture
    [IO.File]::WriteAllText($script:GcuMonsterBaselinePath,'old75 preserved')
    [IO.File]::WriteAllText($script:GcuCpuAppBaselinePath,'seven suites preserved')
    $m=Read-GcuPreparedCpuPackage $f.candidate.packageId $f.candidate.sha256 -MonsterProbe -Gaming60
    Assert ($m.schemaVersion -eq 3 -and $m.scope.kind -ceq 'cpu_gaming60_monster_probe_v1' -and $m.scope.applyPl1 -eq 60)
    $r=Test-GcuCpuAppBaseline $f.candidate.packageId $f.candidate.sha256 -MonsterProbe -Gaming60
    Assert ($r.status -ceq 'verified' -and $r.baselinePackageId -ceq $f.baseline.packageId)
    Assert ((Get-Content -LiteralPath $script:GcuMonsterBaselinePath -Raw) -ceq 'old75 preserved')
    Assert ((Get-Content -LiteralPath $script:GcuCpuAppBaselinePath -Raw) -ceq 'seven suites preserved')
    Assert (-not(Test-Path -LiteralPath (Join-Path (Split-Path $f.candidate.path) 'launch.once')))
}
Check 'Monster60RejectsCrossKindScopeBaselineAndChangedInputBeforeLaunch' {
    :faults foreach($fault in @('default75','seven','scope75','kind75','baseline75','input')){
        $f=New-60Fixture;$script:reached=$false
        switch($fault){
            default75 {Assert-Rejected {Read-GcuPreparedCpuPackage $f.candidate.packageId $f.candidate.sha256 -MonsterProbe};continue faults}
            seven {Assert-Rejected {Read-GcuPreparedCpuPackage $f.candidate.packageId $f.candidate.sha256};continue faults}
            baseline75 {
                $old=New-GcuCpuPackage -MonsterProbe
                [IO.File]::WriteAllText($script:GcuMonster60BaselinePath,(@{schemaVersion=1;packageId=$old.packageId;sha256=$old.sha256}|ConvertTo-Json))
                Assert-Rejected {Test-GcuCpuAppBaseline $f.candidate.packageId $f.candidate.sha256 -MonsterProbe -Gaming60};continue faults
            }
            input {[IO.File]::WriteAllText((Join-Path $script:GcuEvidenceWorkspace 'fixture.dll'),'changed')}
            default {
                $m=Get-Content -LiteralPath $f.candidate.path -Raw|ConvertFrom-Json -Depth 20
                if($fault -eq 'scope75'){$m.scope.applyPl1=75}else{$m.scope.kind='cpu_gaming75_monster_probe_v1'}
                [IO.File]::WriteAllText($f.candidate.path,($m|ConvertTo-Json -Depth 20));$f.candidate.sha256=(Get-FileHash $f.candidate.path).Hash
            }
        }
        Assert-Rejected {Invoke-GcuPreparedCpuPackage $f.candidate.packageId $f.candidate.sha256 -MonsterProbe -Gaming60 -CheckHistory {$script:reached=$true} -Execute {$script:reached=$true}}
        Assert (-not $script:reached -and -not(Test-Path -LiteralPath (Join-Path (Split-Path $f.candidate.path) 'launch.once')))
    }
}
Check 'Monster60CannotSelectSevenSuitePackageOrWorker' {
    $null=New-60Fixture
    $count=@(Get-ChildItem -LiteralPath $script:GcuCpuPackageRoot).Count
    Assert-Rejected {New-GcuCpuPackage -Gaming60}
    Assert (@(Get-ChildItem -LiteralPath $script:GcuCpuPackageRoot).Count -eq $count)
    $run=New-GcuEvidenceRun ([Guid]::NewGuid());$applied=Join-Path $run.path 'applied.json'
    Write-GcuEvidenceFile $applied (Bytes '{}')
    Assert-Rejected {New-GcuCpuWorker -Run $run -Executable (Join-Path $script:GcuEvidenceWorkspace 'fixture.dll') -PackageSha256 ('A'*64) -AppliedPath $applied -InputKind offline_simulation -Gaming60}
    Assert (-not(Test-Path -LiteralPath (Join-Path $run.path 'cpu-request.json')))
}
Check 'Monster60HistoryPrecedesSingleLaunchAndUsedCandidateCannotVerify' {
    $f=New-60Fixture;$script:events=[Collections.Generic.List[string]]::new()
    $r=Invoke-GcuPreparedCpuPackage $f.candidate.packageId $f.candidate.sha256 -MonsterProbe -Gaming60 -CheckHistory {$script:events.Add('history')} -Execute {param($p,$h)$script:events.Add($p.scope.kind);@{status='cancelled';path='fake'}}
    Assert ($r.status -ceq 'cancelled' -and ($script:events -join ',') -ceq 'history,cpu_gaming60_monster_probe_v1')
    Assert-Rejected {Invoke-GcuPreparedCpuPackage $f.candidate.packageId $f.candidate.sha256 -MonsterProbe -Gaming60 -CheckHistory {throw 'never'} -Execute {throw 'never'}}
    Assert-Rejected {Test-GcuCpuAppBaseline $f.candidate.packageId $f.candidate.sha256 -MonsterProbe -Gaming60}
}
Check 'Monster60WrapperCarriesSelectionAcrossVerifyCancelAndElevation' {
    foreach($gaming in @($true,$false)){
        $script:events=[Collections.Generic.List[string]]::new()
        $r=Invoke-GcuMonsterLaunch -Id ([Guid]::NewGuid()) -Hash ('A'*64) -Gaming60:$gaming -Verify {
            param($i,$h,$g)$script:events.Add('verify:'+([bool]$g));@{status='verified';packageId=$i.ToString('D');sha256=$h}
        } -Cancelled {$script:events.Add('cancel');$false} -Elevate {param($i,$h,$g)$script:events.Add('elevate:'+([bool]$g));'fake'}
        Assert ($r -ceq 'fake' -and ($script:events -join ',') -ceq "verify:$gaming,cancel,elevate:$gaming")
    }
}
Check 'Monster60WrapperFailedVerificationAndCancellationNeverElevate' {
    foreach($fault in @('verify','cancel')){
        $script:elevated=$false;$script:fault=$fault
        $body={Invoke-GcuMonsterLaunch -Id ([Guid]::NewGuid()) -Hash ('A'*64) -Gaming60 -Verify {param($i,$h,$g)Assert $g;if($script:fault -eq 'verify'){throw 'input changed'};@{status='verified';packageId=$i.ToString('D');sha256=$h}} -Cancelled {$true} -Elevate {$script:elevated=$true}}
        if($fault -eq 'verify'){Assert-Rejected $body}else{Assert ($null -eq (& $body))}
        Assert (-not $script:elevated)
    }
}
Check 'Monster60RequestSummaryAndWorkerKeepOneKindAndNoScore' {
    $null=New-60Fixture;$run=New-GcuEvidenceRun ([Guid]::NewGuid());$applied=Join-Path $run.path '000003-Applied.json'
    Write-GcuEvidenceFile $applied (Bytes '{}')
    $w=New-GcuCpuWorker -Run $run -Executable (Join-Path $script:GcuEvidenceWorkspace 'fixture.dll') -PackageSha256 ('A'*64) -AppliedPath $applied -InputKind offline_simulation -MonsterProbe -Gaming60
    Assert ($w.request.schemaVersion -eq 2 -and $w.request.diagnosticKind -ceq 'cpu_gaming60_monster_probe_v1' -and $w.request.Count -eq 9)
    Assert ($w.captureFlag -ceq '--capture-gcu-monster-probe' -and $null -eq $w.process)
    $run|Add-Member result @{inputKind='offline_simulation';status='cancelled';recovery='observed_original';closed=$true;evidenceComplete=$true;work=@{measurementCompleted=$false;cleanupConfirmed=$true;diagnosticUsable=$false;stopReason='total_budget'}}
    Complete-GcuCpuDiagnostic -Run $run -PackageSha256 ('A'*64) -MonsterProbe -Gaming60
    $summary=Get-Content -LiteralPath (Join-Path $run.path 'cpu-diagnostic.json') -Raw|ConvertFrom-Json
    Assert ($summary.schemaVersion -eq 2 -and $summary.diagnosticKind -ceq 'cpu_gaming60_monster_probe_v1' -and -not $summary.measurementCompleted)
    foreach($fault in @('none','kind75','score')){
        $v=@{schemaVersion=2;diagnosticKind='cpu_gaming60_monster_probe_v1';runId=$w.request.runId;captureId=$w.request.captureId;packageSha256='A'*64;requestSha256=$w.requestSha256;inputKind='offline_simulation';measurementCompleted=$false;diagnosticUsable=$false;stopReason='total_budget';cancelled=$true;cleanupConfirmed=$true;errors=@();cleanupErrors=@();manifestPath=$null}
        if($fault -eq 'kind75'){$v.diagnosticKind='cpu_gaming75_monster_probe_v1'};if($fault -eq 'score'){$v.measurementCompleted=$true}
        $path=Join-Path $run.path ($fault+'.json');Write-GcuEvidenceFile $path (Bytes ($v|ConvertTo-Json))
        if($fault -eq 'none'){Assert (Read-GcuCpuWorkerResult $path $w.request $w.requestSha256).cleanupConfirmed}
        else{Assert-Rejected {Read-GcuCpuWorkerResult $path $w.request $w.requestSha256}}
    }
}
Check 'Monster60ManifestTailBindsExpectedKindWhile75KeepsSevenArguments' {
    $null=New-60Fixture
    Set-Item -LiteralPath ('Function:'+ $script:realDotnet) -Value {
        $script:manifestArgs=@($args);$global:LASTEXITCODE=0
        '{"measurementCompleted":false,"identityMatched":true,"diagnosticValidated":true,"diagnosticUsable":false,"stopReason":"total_budget"}'
    }
    foreach($kind in @('cpu_gaming60_monster_probe_v1','cpu_gaming75_monster_probe_v1')){
        $capture=[Guid]::NewGuid();$rel='.tools/blender/results/blender-cpu-stage-'+$capture.ToString('N')+'/blender-open-data-manifest.json'
        $manifest=Join-Path $script:GcuEvidenceWorkspace $rel;[void][IO.Directory]::CreateDirectory((Split-Path $manifest));[IO.File]::WriteAllText($manifest,'fixture for injected reader')
        $request=@{schemaVersion=2;diagnosticKind=$kind;runId=[Guid]::NewGuid().ToString('D');captureId=$capture.ToString('D');packageSha256='A'*64;inputKind='offline_simulation';appliedPath='applied.json';appliedSha256='C'*64}
        $v=@{schemaVersion=2;diagnosticKind=$kind;runId=$request.runId;captureId=$request.captureId;packageSha256='A'*64;requestSha256='B'*64;inputKind='offline_simulation';measurementCompleted=$false;diagnosticUsable=$false;stopReason='total_budget';cancelled=$true;cleanupConfirmed=$true;errors=@();cleanupErrors=@();manifestPath=$rel;manifestSha256=(Get-FileHash $manifest).Hash}
        $path=Join-Path $script:GcuEvidenceWorkspace ($capture.ToString('N')+'.json');Write-GcuEvidenceFile $path (Bytes ($v|ConvertTo-Json))
        $r=Read-GcuCpuWorkerResult $path $request ('B'*64) -Executable 'injected-reader.dll'
        Assert ($r.cleanupConfirmed -and -not $r.measurementCompleted)
        Assert ($script:manifestArgs[1] -ceq '--validate-gcu-monster-probe-manifest' -and $script:manifestArgs[4] -ceq $request.runId -and $script:manifestArgs[5] -ceq $request.captureId)
        if($kind -ceq 'cpu_gaming60_monster_probe_v1'){Assert ($script:manifestArgs.Count -eq 10 -and $script:manifestArgs[8] -ceq '--diagnostic-kind' -and $script:manifestArgs[9] -ceq $kind)}
        else{Assert ($script:manifestArgs.Count -eq 8)}
    }
}
Finish-Tests
