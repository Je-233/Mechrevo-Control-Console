. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'RecoveryPackage.ps1')
. (Join-Path $PSScriptRoot 'ConnectionIdentity.ps1')
. (Join-Path $PSScriptRoot 'IdentityTestSupport.ps1')
. (Join-Path $PSScriptRoot 'ProtocolTestSupport.ps1')
$script:GcuRecoveryChecks=Join-Path $PSScriptRoot ('evidence/recovery-integration-'+[Guid]::NewGuid().ToString('N'))
function Run-FieldRecovery([hashtable]$Options=@{}) {
    $fixture=Identity-Fake
    $context=New-GcuConnectionContext -Boundary $fixture.boundary
    $session=Open-GcuPersistentSession -Transport (Fake-Transport) -ClientId 'fake' -Username 'fake' -Password 'never-log'
    $report=(Invoke-GcuSessionOperation $session Query).candidate
    $baseline=ConvertTo-GcuObservation -Before $report -After $report -Snapshot (Snapshot 80) -Firmware @(80,80,165) -FirmwareClosed $true -Identity $context.identity
    Close-GcuPersistentSession $session
    $source=[pscustomobject]@{PSTypeName='Gcu.VerifiedRecoverySource';runId='6eba6d12-7037-4f37-b131-64d72b4d8ccc';identity=$context.identity;baseline=$baseline;baselinePl1=80;appliedPl1=75;files=@()}
    if($Options.identityMismatch){$source.identity='different-old-instance'}
    $transport=Fake-Transport;$script:peer.pl1=if($Options.current80){80}else{75}
    $peer=$script:peer;$state=@{own=$null;firmware=0}
    $transport.OwnEndpoint={if($null -eq $state.own){$state.own=Own-Connection $fixture};$state.own}.GetNewClosure()
    $files=@{
        ReadSnapshot={Snapshot $peer.pl1}.GetNewClosure()
        ReadFirmware={$state.firmware++;@{values=@($peer.pl1,80,165);closed=$true}}.GetNewClosure()
    }
    $run=Invoke-GcuRecoveryFieldSession -Source $source -CheckId ([Guid]::NewGuid()) -ConnectionBoundary $fixture.boundary -Files $files -Transport $transport
    [pscustomobject]@{run=$run;state=$state;peer=$peer;context=$context}
}
Check 'field adapter uses real identity comparison with injected host boundaries' {
    $r=Run-FieldRecovery
    Assert ($r.run.result.status -ceq 'diagnostic_completed' -and $r.run.result.recovery -ceq 'observed_original')
    Assert ($r.run.result.restoreAttempted -and $r.state.firmware -eq 2 -and $r.peer.closed -eq 1)
    $saved=Get-Content -LiteralPath (Join-Path $r.run.path 'completion.json') -Raw
    Assert ($saved -notmatch 'never-log-password|fake-user' -and $saved -match 'field_diagnostic')
    Assert (-not $r.run.result.recoveryConfirmed -and -not $r.run.result.FormalEligible)
}
Check 'field original80 observes once and sends no settings' {
    $r=Run-FieldRecovery @{current80=$true}
    Assert ($r.run.result.status -ceq 'diagnostic_completed' -and $r.state.firmware -eq 1)
    Assert (-not $r.run.result.restoreAttempted)
    Assert (@($r.peer.writes|Where-Object {$_[0] -eq 0x34}).Count -eq 2)
}
Check 'different old instance is rejected before MQTT connect or firmware' {
    Assert-Rejected {Run-FieldRecovery @{identityMismatch=$true}}
    Assert ($script:peer.writes.Count -eq 0)
}
Check 'field recovery works inside the same function loading depth as launch' {
    function Launch-NestedRecovery {
        . (Join-Path $PSScriptRoot 'RecoveryPackage.ps1')
        $script:GcuRecoveryChecks=Join-Path $PSScriptRoot ('evidence/recovery-field-nested-'+[Guid]::NewGuid().ToString('N'))
        Run-FieldRecovery
    }
    $r=Launch-NestedRecovery
    Assert ($r.run.result.status -ceq 'diagnostic_completed' -and $r.run.result.closed)
}
function Run-SourceRecovery([int]$Pl1,[string]$SourceRunId='6eba6d12-7037-4f37-b131-64d72b4d8ccc') {
        $source=Read-GcuRecoverySource -SourceRunId $SourceRunId
        $transport=Fake-Transport;$script:peer.pl1=$Pl1
        $peer=$script:peer
        $files=@{
            ReadSnapshot={if($peer.pl1 -eq 80){$source.baseline.snapshot}else{$source.applied.snapshot}}.GetNewClosure()
            ReadFirmware={@{values=@($peer.pl1,80,165);closed=$true}}.GetNewClosure()
        }
        $run=Invoke-GcuRecoverySession -Source $source -CheckId ([Guid]::NewGuid()) -Transport $transport -ClientId 'fake' -Username 'fake' -Password 'never-log' -ReadIdentity {$source.identity} -ReadSnapshot $files.ReadSnapshot -ReadFirmware $files.ReadFirmware -InputKind offline_simulation
        Assert ($run.result.status -ceq 'simulated_completed' -and $run.result.recovery -ceq $(if($Pl1 -eq 80){'observed_original_without_restore'}else{'observed_original'}))
        Assert ($run.result.restoreAttempted -eq ($Pl1 -eq 75))
        $saved=Get-Content -LiteralPath (Join-Path $run.path 'source.json') -Raw|ConvertFrom-Json
        $expectedFiles=if($SourceRunId -ceq '077ce1b9-3a45-41c6-ab57-8522815742b7'){29}else{27}
        Assert ($saved.files.Count -eq $expectedFiles -and $saved.sourceRunId -ceq $SourceRunId)
        Assert ($peer.pl1 -eq 80 -and $peer.closed -eq 1)
        Assert (@($peer.writes|Where-Object {$_[0] -eq 0x34}).Count -eq $(if($Pl1 -eq 75){5}else{2}))
        Assert ($run.path -like '*evidence*' -and -not $run.result.recoveryConfirmed)
}
foreach($pl1 in @(80,75)){
    Check "actual old source joins current synthetic $pl1 without integer mismatch" {
        Run-SourceRecovery $pl1
    }.GetNewClosure()
    Check "077 aborted capture joins current synthetic $pl1 with all 29 source files" {
        Run-SourceRecovery $pl1 '077ce1b9-3a45-41c6-ab57-8522815742b7'
    }.GetNewClosure()
}
Finish-Tests
