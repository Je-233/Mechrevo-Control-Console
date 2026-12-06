$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'SessionRunner.ps1')
. (Join-Path $PSScriptRoot 'CpuWork.ps1')
. (Join-Path $PSScriptRoot 'ProtocolTestSupport.ps1')
$script:GcuEvidenceResults=Join-Path $PSScriptRoot ('evidence/heartbeat-deadline-'+[Guid]::NewGuid().ToString('N'))

function Receive-AtPingPollTail($Session){
    $clock=$Session.transport.Clock
    $state=@{calls=0;start=$script:peer.now;peer=$script:peer}
    $Session.transport.Clock={
        $state.calls++
        if($state.calls -eq 2){$state.peer.now=$state.start+995000}
        return [long]$state.peer.now
    }.GetNewClosure()
    try {Receive-GcuSessionStep $Session}
    finally {$Session.transport.Clock=$clock}
}

Check 'heartbeat crossing poll end remains usable and receives its pending response next poll' {
    $s=Open-Fake
    $script:peer.now=$s.lastSentTick+300000000
    $frames=@(Receive-AtPingPollTail $s)
    Assert ($frames.Count -eq 0 -and -not $s.faulted -and $null -eq $s.lastError)
    Assert ($null -ne $s.pingDeadline -and $script:peer.rx.Count -eq 1)
    Assert (@($s.trace|Where-Object kind -eq 'pingreq').Count -eq 1)
    $null=Receive-GcuSessionStep $s
    Assert ($null -eq $s.pingDeadline -and -not $s.faulted)
    Assert (@($s.trace|Where-Object kind -eq 'receive_Pingresp').Count -eq 1)
    $window=Invoke-GcuSessionOperation $s Query
    Assert ($window.status -ceq 'candidate_received' -and $window.candidate.service.fields.CPU_PL1 -eq 80)
    Assert (@($s.trace|Where-Object kind -eq 'connect').Count -eq 1)
    Close-GcuPersistentSession $s
}

Check 'heartbeat send reaching its independent 25 second deadline still faults without retry' {
    $s=Open-Fake
    $script:peer.now=$s.lastSentTick+300000000
    $script:peer.options.writeCost=24999
    Assert-Rejected {Receive-AtPingPollTail $s}
    Assert ($s.faulted -and $null -eq $s.pingDeadline)
    Assert (@($s.trace|Where-Object kind -eq 'pingreq').Count -eq 1)
    Assert (@($s.trace|Where-Object kind -eq 'receive_Pingresp').Count -eq 0)
    $writes=$script:peer.writes.Count
    Assert-Rejected {Receive-GcuSessionStep $s}
    Assert-Rejected {Invoke-GcuSessionOperation $s Query}
    Assert ($script:peer.writes.Count -eq $writes)
    Close-GcuPersistentSession $s
}

Check 'heartbeat transport write failure remains a terminal safe error' {
    $s=Open-Fake
    $script:peer.now=$s.lastSentTick+300000000
    $s.transport.Write={param($packet,$timeout)throw [IO.IOException]::new('NEVER_SAVE_PING_FAILURE')}
    Assert-Rejected {Receive-AtPingPollTail $s}
    Assert ($s.faulted -and $s.lastError.category -ceq 'receive_failed')
    Assert ($s.lastError.exceptionType -ceq 'System.IO.IOException')
    Assert (($s.lastError|ConvertTo-Json) -notmatch 'NEVER_SAVE_PING_FAILURE')
    Close-GcuPersistentSession $s
}

Check 'crossed poll does not refresh the outstanding heartbeat response deadline' {
    $s=Open-Fake @{noPingResponse=$true}
    $script:peer.now=$s.lastSentTick+300000000
    $null=Receive-AtPingPollTail $s
    $deadline=$s.pingDeadline
    Assert ($null -ne $deadline -and -not $s.faulted)
    $null=Receive-GcuSessionStep $s
    Assert ($s.pingDeadline -eq $deadline)
    $script:peer.now=$deadline
    Assert-Rejected {Receive-GcuSessionStep $s}
    Assert ($s.faulted -and @($s.trace|Where-Object kind -eq 'pingreq').Count -eq 1)
    Close-GcuPersistentSession $s
}

foreach($crossPoll in @($false,$true)){
    Check "complete fake CPU flow handles two heartbeats and restores 80 W (crossed=$crossPoll)" {
        $captured=@{session=$null}
        $run=Invoke-GcuSessionRun -Transport (Fake-Transport) -RunId ([Guid]::NewGuid()) -ClientId offline -Username offline -Password synthetic -InputKind offline_simulation `
            -ReadIdentity {'synthetic'} -ReadSnapshot {Snapshot $script:peer.pl1} -ReadFirmware {@{values=@($script:peer.pl1,80,165);closed=$true}} `
            -CpuWork {param($session,$run,$accept,$previous)
                $captured.session=$session
                $worker=@{ticks=0;stopRequested=$false;Start={};Exited={param($w)$w.ticks -ge 2 -or $w.stopRequested};Stop={param($w)$w.stopRequested=$true};Close={};Pause={}
                    ReadResult={param($w)@{measurementCompleted=(-not $w.stopRequested);cleanupConfirmed=$true;cancelled=$w.stopRequested;errors=@();cleanupErrors=@();workerResult=$null}}}
                Invoke-GcuCpuWork -Worker $worker -Cancelled {$false} -ObserveDuringWork $accept -Pump {
                    $worker.ticks++
                    $script:peer.now=$session.lastSentTick+300000000
                    if($worker.ticks -eq 2 -and $crossPoll){
                        Receive-AtPingPollTail $session | ForEach-Object {ConvertTo-GcuServiceObservation $_ $previous}
                    }else{
                        Receive-GcuSessionStep $session | ForEach-Object {ConvertTo-GcuServiceObservation $_ $previous}
                    }
                }
            }
        Assert ($run.result.status -ceq 'simulated_completed' -and $run.result.recovery -ceq 'observed_original')
        Assert ($run.result.work.settled -and $run.result.work.cleanupConfirmed -and $run.result.work.measurementCompleted)
        Assert ($run.result.closed -and $run.result.evidenceComplete -and $run.result.errors.Count -eq 0)
        Assert ($script:peer.pl1 -eq 80 -and $run.result.restoreAttempted)
        Assert (@($captured.session.trace|Where-Object kind -eq 'pingreq').Count -eq 2)
        Assert (@($captured.session.trace|Where-Object kind -eq 'receive_Pingresp').Count -eq 2)
        Assert (@($captured.session.trace|Where-Object kind -eq 'connect').Count -eq 1)
        $saved=Get-Content -LiteralPath (Join-Path $run.path 'completion.json') -Raw | ConvertFrom-Json
        Assert ($saved.value.status -ceq 'simulated_completed' -and $saved.value.recovery -ceq 'observed_original')
    }
}
Finish-Tests
