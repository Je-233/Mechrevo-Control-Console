. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'SessionRunner.ps1')
. (Join-Path $PSScriptRoot 'ProtocolTestSupport.ps1')
$script:GcuEvidenceResults=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot ('../gcu-monster-60w-implementation-20261206/ps/flow-'+[Guid]::NewGuid().ToString('N'))))
# Exercise the old default before the fixed-target interface exists, so RED observes behavior.
$target60=if((Get-Command Invoke-GcuOfflineFlow).Parameters.ContainsKey('ApplyPl1')){@{ApplyPl1=60}}else{@{}}
function Fixed60-Observation([int]$Power){
    $r=[pscustomobject]@{service=@{code='replayed_status';operatingMode=1;fields=@{
        OfficeProfileIndex=0;GamingProfileIndex=0;TurboProfileIndex=0;ProfileName='Mode1_Profile1'
        CPU_PL1=$Power;CPU_PL1Minimum=10;CPU_PL1Maximum=80;CPU_PL2=80;CPU_PL2Minimum=10;CPU_PL2Maximum=80
        CPU_PL4=165;CPU_PL4Minimum=10;CPU_PL4Maximum=165;CPU_AmdSPL=55;CPU_AmdSPPT=55
    }}}
    ConvertTo-GcuObservation $r $r (Snapshot $Power) @($Power,80,165) $true 'same'
}
function Fixed60-Flow([string]$Fault='none'){
    $script:fault60=$Fault;$script:events60=[Collections.Generic.List[string]]::new();$script:accepted60=$null
    $boundary=@{
        Observe={param($stage)
            $script:events60.Add($stage)
            $power=if($stage -in @('Applied','BeforeRestore')){60}else{80}
            if($stage -eq 'BeforeRestore' -and $script:fault60 -in @('original','wrong75')){$power=if($script:fault60 -eq 'original'){80}else{75}}
            $o=Fixed60-Observation $power
            if($script:fault60 -eq 'minimum'){$o.before.CPU_PL1Minimum=65;$o.after.CPU_PL1Minimum=65}
            if($stage -eq 'BeforeRestore' -and $script:fault60 -eq 'nonPl1'){$o.snapshot=ConvertFrom-GcuProfileBytes (Bytes ((Profile 60).Replace('"Offset":0','"Offset":1'))) (Bytes 'mode-baseline')}
            $o
        }
        Send={param($request,$approve)
            $operation=if($request.PL1 -ceq '80'){'Restore'}else{'Apply'}
            $pending=@();if($operation -eq 'Restore' -and $script:fault60 -eq 'pending75'){$pending=@((Fixed60-Observation 75))}
            if(-not (& $approve $operation $pending 'same')){return $false}
            $script:events60.Add('send'+$request.PL1);$true
        }
        Wait={throw '60 must not run no-load wait'}
        Work={param($accept)
            $script:events60.Add('work')
            $script:accepted60=& $accept (Fixed60-Observation $(if($script:fault60 -eq 'heartbeat75'){75}else{60}))
            $script:events60.Add('cleanup')
            @{started=$true;settled=$true;cleanupConfirmed=($script:fault60 -ne 'unclean');measurementCompleted=$false;cancelled=$true;errors=@();workerResult=$null}
        }
        Cancelled={$false};Record={param($stage,$value)};Close={$script:events60.Add('close')}
    }
    if($Fault -eq 'noWork'){$boundary.Remove('Work')}
    Invoke-GcuOfflineFlow -Boundary $boundary @target60
}
Check 'Monster60ProfileUsesNormalized60AndPreservesNonPl1' {
    foreach($raw in @('60','60.0','6e1','600e-1')){
        $s=ConvertFrom-GcuProfileBytes (Bytes ((Profile 60).Replace('"PL1":60',('"PL1":'+$raw)))) (Bytes 'mode-baseline')
        Assert (Compare-GcuProfileSnapshot (Snapshot 80) $s Applied @target60).matched
    }
    Assert (-not (Compare-GcuProfileSnapshot (Snapshot 80) (Snapshot 75) Applied @target60).matched)
    Assert (-not (Compare-GcuProfileSnapshot (Snapshot 80) (Snapshot 60) Applied).matched)
    Assert (Compare-GcuProfileSnapshot (Snapshot 80) (Snapshot 80) Restored @target60).matched
    $changed=ConvertFrom-GcuProfileBytes (Bytes ((Profile 60).Replace('"PL2":80','"PL2":79'))) (Bytes 'mode-baseline')
    Assert (-not (Compare-GcuProfileSnapshot (Snapshot 80) $changed Applied @target60).matched)
}
Check 'Monster60FlowRestores80OnlyAfterCleanup' {
    $r=Fixed60-Flow
    Assert ($r.recovery -ceq 'observed_original' -and $r.status -ceq 'cancelled' -and $script:accepted60)
    Assert (($script:events60 -join ',') -ceq 'Baseline,send60,Applied,work,cleanup,BeforeRestore,send80,Restored,close')
}
Check 'Monster60Original80NeedsNoRestoreWrite' {
    $r=Fixed60-Flow original
    Assert ($r.recovery -ceq 'observed_original_without_restore' -and -not $r.restoreAttempted -and -not $script:events60.Contains('send80'))
}
Check 'Monster60UnknownCleanupCannotRestore' {
    $r=Fixed60-Flow unclean
    Assert ($r.applyAttempted -and $r.recovery -ceq 'unconfirmed' -and -not $r.restoreAttempted -and -not $script:events60.Contains('BeforeRestore'))
}
Check 'Monster60Current75AndNonPl1ChangesCannotRestore' {
    foreach($fault in @('wrong75','nonPl1','pending75')){
        $r=Fixed60-Flow $fault
        Assert ($r.applyAttempted -and $r.recovery -ceq 'unconfirmed' -and -not $r.restoreAttempted -and -not $script:events60.Contains('send80'))
    }
}
Check 'Monster60Heartbeat75StopsWorkWithoutReapply' {
    $r=Fixed60-Flow heartbeat75
    Assert (-not $script:accepted60 -and $r.errors.Contains('work:pl1_changed'))
    Assert (@($script:events60|Where-Object {$_ -ceq 'send60'}).Count -eq 1)
}
Check 'Monster60UnsupportedMinimumRejectsBeforeApply' {
    $r=Fixed60-Flow minimum
    Assert (-not $r.applyAttempted -and -not $script:events60.Contains('send60') -and -not $script:events60.Contains('work'))
}
Check 'Monster60CannotEnterNoLoadWaitOrChooseArbitraryPower' {
    Assert-Rejected {Fixed60-Flow noWork}
    Assert (-not $script:events60.Contains('send60'))
    Assert-Rejected {Compare-GcuProfileSnapshot (Snapshot 80) (Snapshot 70) Applied -ApplyPl1 70}
    $t=Fake-Transport
    Assert-Rejected {Open-GcuPersistentSession -Transport $t -ClientId fake -Username fake -Password fake -ApplyPl1 70}
    Assert ($script:peer.writes.Count -eq 0)
}
Check 'Monster60ProtocolSendsOnly60Then80Once' {
    $s=Open-GcuPersistentSession -Transport (Fake-Transport) -ClientId fake -Username fake -Password fake @target60
    $null=Invoke-GcuSessionOperation $s Apply
    Assert ($script:peer.lastPayload -ceq '{"Action":"SET_OPERATING_MODE_DETAIL","PL1":"60"}')
    Assert-Rejected {Invoke-GcuSessionOperation $s Apply}
    $null=Invoke-GcuSessionOperation $s Restore
    Assert ($script:peer.lastPayload -ceq '{"Action":"SET_OPERATING_MODE_DETAIL","PL1":"80"}')
    Assert-Rejected {Invoke-GcuSessionOperation $s Restore}
    Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0x34}).Count -eq 2)
    Close-GcuPersistentSession $s
}
Check 'Monster60SessionRunnerCarriesTargetThroughProtocolAndEvidence' {
    $run=Invoke-GcuSessionRun -Transport (Fake-Transport) -RunId ([Guid]::NewGuid()) -ClientId fake -Username fake -Password fake -InputKind offline_simulation @target60 `
        -ReadIdentity {'same'} -ReadSnapshot {Snapshot $script:peer.pl1} -ReadFirmware {@{values=@($script:peer.pl1,80,165);closed=$true}} `
        -CpuWork {param($session,$run,$accept,$previous)
            Assert ($previous.before.CPU_PL1 -eq 60 -and $script:peer.pl1 -eq 60)
            @{started=$true;settled=$true;cleanupConfirmed=$true;measurementCompleted=$false;cancelled=$true;errors=@();workerResult=$null}
        }
    if($run.result.recovery -cne 'observed_original' -or -not $run.result.evidenceComplete -or -not $run.result.closed){throw ('Session did not settle: '+$run.result.recovery+'; '+($run.result.errors -join ','))}
    $apply=Get-Content -LiteralPath (Join-Path $run.path '000002-BeforeApply.json') -Raw|ConvertFrom-Json
    Assert ($apply.value.PL1 -ceq '60' -and $script:peer.pl1 -eq 80)
}
. (Join-Path $PSScriptRoot 'FieldSession.ps1')
. (Join-Path $PSScriptRoot 'IdentityTestSupport.ps1')
$script:GcuEvidenceResults=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot ('../gcu-monster-60w-implementation-20261206/ps/field-'+[Guid]::NewGuid().ToString('N'))))
Check 'Monster60FieldAdapterUsesInjectedIdentityAndFixedTarget' {
    $f=Identity-Fake;$t=Fake-Transport;$capturedPeer=$script:peer
    $state=@{own=$null}
    $t.OwnEndpoint={if($null -eq $state.own){$state.own=Own-Connection $f};$state.own}.GetNewClosure()
    $files=@{ReadSnapshot={Snapshot $capturedPeer.pl1}.GetNewClosure();ReadFirmware={@{values=@($capturedPeer.pl1,80,165);closed=$true}}.GetNewClosure()}
    $r=Invoke-GcuFieldSession -RunId ([Guid]::NewGuid()) -ConnectionBoundary $f.boundary -Files $files -Transport $t -ApplyPl1 60 -CpuWork {
        param($session,$evidence,$accept,$previous)
        Assert ($previous.before.CPU_PL1 -eq 60)
        @{started=$true;settled=$true;cleanupConfirmed=$true;measurementCompleted=$false;cancelled=$true;errors=@();workerResult=$null}
    }
    if($r.result.recovery -cne 'observed_original'){throw ('Field did not restore: '+($r.result.errors -join ','))}
    Assert ($r.result.inputKind -ceq 'field_diagnostic' -and $r.result.status -ceq 'cancelled' -and $script:peer.pl1 -eq 80)
    Assert (-not $r.result.hardwareVerified -and -not $r.result.FormalEligible)
}
Finish-Tests
