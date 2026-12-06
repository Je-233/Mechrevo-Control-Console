. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'SessionRunner.ps1')
. (Join-Path $PSScriptRoot 'ConnectionIdentity.ps1')
. (Join-Path $PSScriptRoot 'IdentityTestSupport.ps1')
. (Join-Path $PSScriptRoot 'ProtocolTestSupport.ps1')
$source=Join-Path $PSScriptRoot 'FieldSession.ps1';if(Test-Path $source){. $source}
$script:GcuEvidenceResults=Join-Path $PSScriptRoot ('evidence/field-session-'+[Guid]::NewGuid().ToString('N'))
function Run-FieldFake([switch]$Conflict,[switch]$NameConflict){
    $f=Identity-Fake;$t=Fake-Transport;$capturedPeer=$script:peer
    $state=@{own=$null;reads=0;conflict=$Conflict.IsPresent;nameConflict=$NameConflict.IsPresent;snapshots=0}
    $t.OwnEndpoint={if($null -eq $state.own){$state.own=Own-Connection $f};$state.own}.GetNewClosure()
    $files=@{
        ReadSnapshot={
            $state.snapshots++;$snapshot=Snapshot $capturedPeer.pl1
            if($state.nameConflict -and $state.snapshots -eq 2){$snapshot=ConvertFrom-GcuProfileBytes -ProfileBytes (Bytes ((Profile $capturedPeer.pl1).Replace('Mode1_Profile1','Mode1_Profile2'))) -MainOptionBytes (Bytes 'mode-baseline')}
            $snapshot
        }.GetNewClosure()
        ReadFirmware={$state.reads++;if($state.conflict -and $state.reads -eq 2){$f.state.processStart='changed'};@{values=@($capturedPeer.pl1,80,165);closed=$true}}.GetNewClosure()
    }
    $run=Invoke-GcuFieldSession -RunId ([Guid]::NewGuid()) -ConnectionBoundary $f.boundary -Files $files -Transport $t
    return $run
}
Check 'field assembly runs fixed protocol with all host boundaries replaced' {
    $r=Run-FieldFake
    Assert ($r.result.inputKind -ceq 'field_diagnostic' -and $r.result.status -ceq 'diagnostic_completed')
    Assert ($script:peer.closed -eq 1 -and $r.result.restoreAttempted)
    $saved=Get-Content -LiteralPath (Join-Path $r.path 'completion.json') -Raw
    Assert ($saved -notmatch 'never-log-password|fake-user');Assert ($saved -match 'field_diagnostic')
}
Check 'real identity adapter rejects a changed service instance and skips restoration' {
    $r=Run-FieldFake -Conflict
    Assert ($r.result.status -ceq 'conflict');Assert ($r.result.applyAttempted -and -not $r.result.restoreAttempted)
    Assert ($script:peer.closed -eq 1)
}
Check 'observed disk Name change is retained even if the next snapshot returns to baseline' {
    $r=Run-FieldFake -NameConflict
    Assert ($r.result.status -ceq 'conflict');Assert (-not $r.result.restoreAttempted)
    Assert ($r.result.observations.Applied.snapshot.name -ceq 'Mode1_Profile2')
}
Finish-Tests
