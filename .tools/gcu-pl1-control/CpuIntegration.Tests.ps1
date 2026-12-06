. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'SessionRunner.ps1')
. (Join-Path $PSScriptRoot 'ProtocolTestSupport.ps1')
$script:GcuEvidenceResults=Join-Path $PSScriptRoot ('evidence/cpuintegration-'+[Guid]::NewGuid().ToString('N'))
function Invoke-CpuIntegration([bool]$Clean=$true) {
    $script:clean=$Clean;$script:counts=@{snapshot=0;firmware=0};$transport=Fake-Transport @{}
    Invoke-GcuSessionRun -Transport $transport -RunId ([Guid]::NewGuid()) -ClientId 'offline' -Username 'offline' -Password 'offline' -InputKind offline_simulation `
        -ReadIdentity {'synthetic'} -ReadSnapshot {$script:counts.snapshot++;Snapshot $script:peer.pl1} `
        -ReadFirmware {$script:counts.firmware++;@{values=@($script:peer.pl1,80,165);closed=$true}} `
        -CpuWork {param($session,$run,$accept,$previous)
            Assert (Test-Path (Join-Path $run.path '000003-Applied.json'))
            [pscustomobject]@{started=$true;settled=$true;cleanupConfirmed=$script:clean;measurementCompleted=$true;cancelled=$false;errors=@();workerResult=$null}
        }
}
Check 'CPU stage result survives evidence projection' {
    $r=Invoke-CpuIntegration
    Assert ($r.result.status -eq 'simulated_completed')
    Assert ($script:counts.firmware -eq 4 -and $script:counts.snapshot -eq 4)
    $saved=Get-Content (Join-Path $r.path 'completion.json') -Raw|ConvertFrom-Json -Depth 60
    Assert ($saved.value.work.cleanupConfirmed -eq $true)
}
Check 'unclean CPU prevents restore queries and preserves failure' {
    $r=Invoke-CpuIntegration $false
    Assert ($r.result.status -eq 'failed' -and $r.result.recovery -eq 'unconfirmed')
    Assert ($script:counts.firmware -eq 2 -and $script:counts.snapshot -eq 2)
    Assert ($script:peer.pl1 -eq 75)
}
function Invoke-NestedCpuFixture {
    . (Join-Path $PSScriptRoot 'FieldSession.ps1')
    . (Join-Path $PSScriptRoot 'IdentityTestSupport.ps1')
    . (Join-Path $PSScriptRoot 'ProtocolTestSupport.ps1')
    . (Join-Path $PSScriptRoot 'CpuPackage.ps1')
    . (Join-Path $PSScriptRoot 'CpuWork.ps1')
    $script:GcuEvidenceResults=Join-Path $PSScriptRoot ('evidence/nested-cpu-'+[Guid]::NewGuid().ToString('N'))
    $f=Identity-Fake;$transport=Fake-Transport;$ownState=@{tuple=$null}
    $transport.OwnEndpoint={if($null -eq $ownState.tuple){$ownState.tuple=Own-Connection $f};$ownState.tuple}
    $files=@{ReadSnapshot={Snapshot $script:peer.pl1};ReadFirmware={@{values=@($script:peer.pl1,80,165);closed=$true}}}
    $work={param($session,$evidence,$accept,$previous)
        $worker=@{ticks=0;Start={param($w)$w.ticks=0};Exited={param($w)$w.ticks -ge 3};Stop={};Close={};Pause={}
            ReadResult={@{measurementCompleted=$false;cleanupConfirmed=$true;cancelled=$true;errors=@();cleanupErrors=@();workerResult=$null}}}
        Invoke-GcuCpuWork -Worker $worker -Cancelled {$true} -ObserveDuringWork $accept -Pump {
            $worker.ticks++
            Receive-GcuSessionStep $session | ForEach-Object {ConvertTo-GcuServiceObservation $_ $previous}
        }
    }
    $run=Invoke-GcuFieldSession -RunId ([Guid]::NewGuid()) -ConnectionBoundary $f.boundary -Transport $transport -Files $files -CpuWork $work
    Write-GcuEvidenceFile (Join-Path $run.path 'cpu-worker-started.once') (Bytes '{"synthetic":true}')
    Complete-GcuCpuDiagnostic -Run $run -PackageSha256 ('A'*64)
    return $run
}
Check 'nested CPU callbacks retain worker cleanup and diagnostic source' {
    $run=Invoke-NestedCpuFixture
    Assert ($run.result.work.cancelled -and $run.result.work.cleanupConfirmed -and $run.result.recovery -eq 'observed_original')
    $summary=Get-Content (Join-Path $run.path 'cpu-diagnostic.json') -Raw|ConvertFrom-Json -Depth 20
    Assert ($summary.kind -eq 'gcu_cpu_diagnostic' -and $summary.inputKind -eq 'field_diagnostic' -and -not $summary.formalEligible)
    foreach($file in $summary.files){Assert ((Get-FileHash -LiteralPath (Join-Path $script:GcuEvidenceWorkspace $file.path)).Hash -ceq $file.sha256)}
    Assert (Test-Path (Join-Path $run.path 'cpu-worker-started.once'))
    Assert (@($summary.files|Where-Object { [IO.Path]::GetFileName($_.path) -eq 'cpu-worker-started.once' }).Count -eq 0)
    Assert-Rejected {Complete-GcuCpuDiagnostic -Run $run -PackageSha256 ('A'*64)}
}
Check 'manifest failure remains independent of cleanup and conditional restore in summary' {
    . (Join-Path $PSScriptRoot 'CpuWork.ps1')
    . (Join-Path $PSScriptRoot 'CpuPackage.ps1')
    $script:GcuEvidenceResults=Join-Path $PSScriptRoot ('evidence/manifest-cpu-'+[Guid]::NewGuid().ToString('N'))
    Assert ([IO.Path]::GetFullPath($script:GcuEvidenceResults).StartsWith((Join-Path $PSScriptRoot 'evidence')+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase))
    foreach($mismatch in @($false,$true)){
        $script:badPackage=$mismatch;$script:readAfterExit=$false
        $transport=Fake-Transport @{}
        $run=Invoke-GcuSessionRun -Transport $transport -RunId ([Guid]::NewGuid()) -ClientId 'offline' -Username 'offline' -Password 'offline' -InputKind offline_simulation `
            -ReadIdentity {'synthetic'} -ReadSnapshot {Snapshot $script:peer.pl1} `
            -ReadFirmware {@{values=@($script:peer.pl1,80,165);closed=$true}} `
            -CpuWork {param($session,$run,$accept,$previous)
                $request=@{runId=$run.runId;captureId=[Guid]::NewGuid().ToString('D');packageSha256=('A'*64);inputKind='offline_simulation'}
                Write-GcuEvidenceFile (Join-Path $run.path 'cpu-request.json') (Bytes ($request|ConvertTo-Json))
                $resultPath=Join-Path $run.path 'cpu-worker-result.json'
                $value=@{schemaVersion=1;runId=$request.runId;captureId=$request.captureId;requestSha256=('B'*64);packageSha256=$(if($script:badPackage){'C'*64}else{$request.packageSha256});inputKind=$request.inputKind;
                    measurementCompleted=$true;cleanupConfirmed=$true;cancelled=$false;errors=@();cleanupErrors=@();manifestPath=$null;manifestSha256=$null}
                Write-GcuEvidenceFile $resultPath (Bytes ($value|ConvertTo-Json))
                $worker=@{ticks=0;Start={};Exited={param($w)$w.ticks -ge 3};Stop={};Close={};Pause={}
                    ReadResult={param($w)Assert ($w.ticks -eq 3);$script:readAfterExit=$true;Read-GcuCpuWorkerResult $resultPath $request ('B'*64)}}
                Invoke-GcuCpuWork -Worker $worker -Cancelled {$false} -ObserveDuringWork $accept -Pump {
                    $worker.ticks++
                    Receive-GcuSessionStep $session | ForEach-Object {ConvertTo-GcuServiceObservation $_ $previous}
                }
            }
        Complete-GcuCpuDiagnostic $run ('A'*64)
        $summary=Get-Content (Join-Path $run.path 'cpu-diagnostic.json') -Raw|ConvertFrom-Json
        Assert ($script:readAfterExit -and $summary.status -eq 'failed' -and -not $summary.measurementCompleted)
        Assert ($summary.cleanupConfirmed -eq (-not $mismatch))
        Assert ($run.result.work.errors.Count -gt 0)
        Assert ($summary.recovery -eq $(if($mismatch){'unconfirmed'}else{'observed_original'}))
        Assert ($script:peer.pl1 -eq $(if($mismatch){75}else{80}))
    }
}
Finish-Tests

