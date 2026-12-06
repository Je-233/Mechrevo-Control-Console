. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'ProfileSnapshot.ps1')
. (Join-Path $PSScriptRoot 'OfflineFlow.ps1')
function Cpu-Observation([int]$Power) {
    $r=[pscustomobject]@{service=@{code='replayed_status';operatingMode=1;fields=@{
        OfficeProfileIndex=0;GamingProfileIndex=0;TurboProfileIndex=0;ProfileName='Mode1_Profile1'
        CPU_PL1=$Power;CPU_PL1Minimum=10;CPU_PL1Maximum=80;CPU_PL2=80;CPU_PL2Minimum=10;CPU_PL2Maximum=80
        CPU_PL4=165;CPU_PL4Minimum=10;CPU_PL4Maximum=165;CPU_AmdSPL=55;CPU_AmdSPPT=55
    }}}
    ConvertTo-GcuObservation $r $r (Snapshot $Power) @($Power,80,165) $true 'same'
}
function Cpu-Flow([string]$Mode='complete') {
    $script:mode=$Mode;$script:events=[Collections.Generic.List[string]]::new()
    $script:next=$true
    $boundary=@{
        Observe={param($stage)$script:events.Add($stage);Cpu-Observation $(if($stage -in @('Applied','BeforeRestore')){75}else{80})}
        Send={param($request)$script:events.Add('send'+$request.PL1)}
        Wait={throw 'CPU flow must use Work'}
        Work={param($accept)
            $script:events.Add('Start')
            if($script:mode -eq 'throw'){throw 'uncertain start'}
            if($script:mode -in @('conflict','drift','record')){
                $o=Cpu-Observation 75
                if($script:mode -eq 'conflict'){$o.before.GamingProfileIndex=1}
                if($script:mode -eq 'drift'){$o.before.CPU_PL1=70}
                $script:next=& $accept $o
            }
            $script:events.Add('Cleanup');$script:events.Add('Exit')
            [pscustomobject]@{started=$true;settled=$true;cleanupConfirmed=($script:mode -ne 'unclean');measurementCompleted=($script:mode -eq 'complete');cancelled=($script:mode -eq 'cancel');errors=@();workerResult=$null}
        }
        Cancelled={param($stage)$false}
        Record={param($stage,$value)if($script:mode -eq 'record' -and $stage -eq 'Wait0'){throw 'disk failure'}}
        Close={$script:events.Add('Close')}
    }
    Invoke-GcuOfflineFlow -Boundary $boundary
}
Check 'WorkCleanupPrecedesRestore' {
    $r=Cpu-Flow
    Assert ($r.status -eq 'simulated_completed')
    Assert (($script:events -join ',') -eq 'Baseline,send75,Applied,Start,Cleanup,Exit,BeforeRestore,send80,Restored,Close')
}
Check 'CancelledWorkStillDrains' {
    $r=Cpu-Flow cancel
    Assert ($r.status -eq 'cancelled' -and $r.recovery -eq 'observed_original')
    Assert ($script:events.IndexOf('Exit') -lt $script:events.IndexOf('send80'))
}
Check 'ExitedWithoutCleanupDoesNotRestore' {
    $r=Cpu-Flow unclean
    Assert ($r.status -eq 'failed' -and $r.recovery -eq 'unconfirmed')
    Assert (-not $script:events.Contains('send80'))
}
Check 'StartUncertainDoesNotRestore' {
    $r=Cpu-Flow throw
    Assert (-not $script:events.Contains('send80'));Assert ($r.recovery -eq 'unconfirmed')
}
Check 'WorkConflictStopsAndLatches' {
    $r=Cpu-Flow conflict
    Assert (-not $script:next -and $r.status -eq 'conflict')
    Assert (-not $script:events.Contains('send80'))
}
Check 'Pl1DriftStopsWithoutReapply' {
    $r=Cpu-Flow drift
    Assert (-not $script:next -and $r.status -eq 'failed')
    Assert (@($script:events|Where-Object {$_ -eq 'send75'}).Count -eq 1)
    Assert ($r.recovery -eq 'observed_original')
}
Check 'EvidenceFailureStopsWorkButDoesNotSkipSafeRestore' {
    $r=Cpu-Flow record
    Assert (-not $script:next -and -not $r.evidenceComplete)
    Assert ($r.recovery -eq 'observed_original')
}
Check 'MeasurementFailureWithCleanExitStillRestores' {
    $r=Cpu-Flow failed
    Assert ($r.status -eq 'failed' -and $r.recovery -eq 'observed_original')
}
Finish-Tests

