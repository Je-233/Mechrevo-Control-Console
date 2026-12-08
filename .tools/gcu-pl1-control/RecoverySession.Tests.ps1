. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'ProfileSnapshot.ps1')
. (Join-Path $PSScriptRoot 'PersistentMqtt.ps1')
. (Join-Path $PSScriptRoot 'OfflineFlow.ps1')
. (Join-Path $PSScriptRoot 'ProtocolTestSupport.ps1')
if(Test-Path (Join-Path $PSScriptRoot 'RecoverySession.ps1')){. (Join-Path $PSScriptRoot 'RecoverySession.ps1')}
$script:GcuRecoveryChecks=Join-Path $PSScriptRoot ('evidence/recovery-session-'+[Guid]::NewGuid().ToString('N'))
function Source {
    $t=Fake-Transport
    $session=Open-GcuPersistentSession -Transport $t -ClientId 'fake' -Username 'fake' -Password 'never-log-secret'
    $report=(Invoke-GcuSessionOperation $session Query).candidate
    $b=ConvertTo-GcuObservation -Before $report -After $report -Snapshot (Snapshot 80) -Firmware @(80,80,165) -FirmwareClosed $true -Identity 'old-identity'
    $b|Add-Member identityBefore 'old-identity';$b|Add-Member identityAfter 'old-identity'
    Close-GcuPersistentSession $session
    [pscustomobject]@{PSTypeName='Gcu.VerifiedRecoverySource';runId='11111111-1111-4111-8111-111111111111';identity='old-identity';baseline=$b;applied=$null;baselinePl1=80;appliedPl1=75;files=@()}
}
function Run-Recovery([hashtable]$Options=@{}) {
    $source=Source
    if($Options.ContainsKey('applied')){$source.appliedPl1=$Options.applied}
    $script:recoveryOptions=$Options;$script:snapshotReads=0;$script:firmwareReads=0;$script:identityReads=0
    $id=[Guid]::NewGuid();$script:recoveryPath=Join-Path $script:GcuRecoveryChecks $id.ToString('N')
    $transport=Fake-Transport
    $script:peer.pl1=if($Options.ContainsKey('current')){$Options.current}else{75}
    if($Options.closeFailure){$transport.Close={$script:peer.closed++;throw 'secret-close-message'}}
    if($Options.initFailure){$transport.Write={throw 'secret-connect-message'}}
    if($Options.disconnectFailure){
        $script:disconnectWrite=$transport.Write
        $transport.Write={param($packet,$timeout)
            if($packet[0] -eq 0xE0){throw 'secret-disconnect-message'}
            & $script:disconnectWrite $packet $timeout
        }
    }
    if($Options.blockEvidence){
        $script:evidenceWrite=$transport.Write
        $transport.Write={param($packet,$timeout)
            & $script:evidenceWrite $packet $timeout
            if($packet[0] -eq 0x82){
                [IO.File]::WriteAllText((Join-Path $script:recoveryPath $script:recoveryOptions.blockEvidence),'preserved-evidence')
            }
        }
    }
    if($Options.writeFailure -or $Options.postWriteConflict -or $Options.cancelAfterWrite){
        $script:writeBase=$transport.Write
        $transport.Write={param($packet,$timeout)
            & $script:writeBase $packet $timeout
            if($packet[0] -eq 0x34 -and $script:peer.lastPayload -match '"PL1":"80"'){
                if($script:recoveryOptions.cancelAfterWrite){[IO.File]::WriteAllText((Join-Path $script:recoveryPath 'cancel.request'),'')}
                if($script:recoveryOptions.writeFailure){throw 'secret-write-message'}
            }
            if($packet[0] -eq 0x62 -and $script:peer.lastPayload -match '"PL1":"80"' -and $script:recoveryOptions.postWriteConflict){$script:peer.rx.Enqueue((Status-Packet 75))}
        }
    }
    $argsMap=@{Source=$source;CheckId=$id;Transport=$transport;ClientId='offline-id';Username='offline-user';Password='never-log-secret';InputKind='offline_simulation'
        ReadIdentity={
            $script:identityReads++
            if($script:recoveryOptions.identityChange -eq $script:identityReads){return 'changed'}
            if($script:recoveryOptions.queuedConflict -and $script:identityReads -eq 3){$script:peer.rx.Enqueue((Status-Packet 70))}
            if($script:recoveryOptions.ContainsKey('queuedPower') -and $script:identityReads -eq 3){$script:peer.rx.Enqueue((Status-Packet $script:recoveryOptions.queuedPower))}
            if($script:recoveryOptions.cancelBeforeSend -and $script:identityReads -eq 3){[IO.File]::WriteAllText((Join-Path $script:recoveryPath 'cancel.request'),'')}
            'old-identity'
        }
        ReadSnapshot={
            $script:snapshotReads++
            if($script:recoveryOptions.cancelAtCurrent -and $script:snapshotReads -eq 1){[IO.File]::WriteAllText((Join-Path $script:recoveryPath 'cancel.request'),'')}
            if($script:recoveryOptions.extraConflict -and $script:snapshotReads -eq 1){$script:peer.rx.Enqueue((Status-Packet 70))}
            $snapshot=Snapshot $script:peer.pl1
            if($script:recoveryOptions.profileChange){$snapshot=ConvertFrom-GcuProfileBytes -ProfileBytes (Bytes ((Profile $script:peer.pl1).Replace('"Offset":0','"Offset":1'))) -MainOptionBytes (Bytes 'mode-baseline')}
            if($script:recoveryOptions.mainChange){$snapshot=ConvertFrom-GcuProfileBytes -ProfileBytes (Bytes (Profile $script:peer.pl1)) -MainOptionBytes (Bytes 'changed')}
            $snapshot
        }
        ReadFirmware={
            $script:firmwareReads++
            if(($script:recoveryOptions.failRestored -and $script:firmwareReads -eq 2) -or $script:recoveryOptions.firmwareReadFailureAt -eq $script:firmwareReads){throw 'secret-firmware-message'}
            [pscustomobject]@{values=@($script:peer.pl1,80,165);closed=(-not $script:recoveryOptions.firmwareCloseFailure -and $script:recoveryOptions.firmwareCloseFailureAt -ne $script:firmwareReads)}
        }
    }
    Invoke-GcuRecoverySession @argsMap
}
function Settings { @($script:peer.writes | Where-Object {$_[0] -eq 0x34 -and [Text.Encoding]::UTF8.GetString($_) -match 'SET_OPERATING_MODE_DETAIL'}) }
Check 'original 80 needs two queries one group and zero writes' {
    $r=Run-Recovery @{current=80}
    Assert ($r.result.status -ceq 'simulated_completed');Assert ($r.result.recovery -ceq 'observed_original_without_restore')
    Assert (-not $r.result.restoreAttempted);Assert (@(Settings).Count -eq 0)
    Assert ($script:snapshotReads -eq 1 -and $script:firmwareReads -eq 1)
    Assert (@($script:peer.writes | Where-Object {$_[0] -eq 0x34}).Count -eq 2)
}
Check 'applied 75 sends only one 80 with four queries and fixed readback' {
    $r=Run-Recovery
    Assert ($r.result.status -ceq 'simulated_completed');Assert ($r.result.recovery -ceq 'observed_original')
    Assert $r.result.restoreAttempted;Assert (@(Settings).Count -eq 1)
    Assert ([Text.Encoding]::UTF8.GetString(@(Settings)[0]) -match '"PL1":"80"')
    Assert ($script:snapshotReads -eq 2 -and $script:firmwareReads -eq 2)
    Assert (@($script:peer.writes | Where-Object {$_[0] -eq 0x34}).Count -eq 5)
    Assert ($script:peer.closed -eq 1 -and $script:peer.pl1 -eq 80)
}
Check 'applied 60 sends only one 80 and records its source power' {
    $r=Run-Recovery @{applied=60;current=60}
    Assert ($r.result.status -ceq 'simulated_completed' -and $r.result.recovery -ceq 'observed_original')
    Assert ($r.result.restoreAttempted -and @(Settings).Count -eq 1 -and $script:peer.pl1 -eq 80)
    $saved=Get-Content -LiteralPath (Join-Path $r.path 'source.json') -Raw|ConvertFrom-Json
    Assert ($saved.schemaVersion -eq 2 -and $saved.appliedPl1 -eq 60 -and $saved.baselinePl1 -eq 80)
}
Check '60 source already at80 is zero-write original observation' {
    $r=Run-Recovery @{applied=60;current=80}
    Assert ($r.result.status -ceq 'simulated_completed' -and $r.result.recovery -ceq 'observed_original_without_restore')
    Assert (-not $r.result.restoreAttempted -and @(Settings).Count -eq 0 -and $script:firmwareReads -eq 1)
}
foreach($options in @(@{applied=60;current=75},@{applied=75;current=60})){
    Check ('cross-power recovery conflicts with zero writes '+$options.applied) {
        $r=Run-Recovery $options
        Assert ($r.result.status -ceq 'conflict' -and -not $r.result.restoreAttempted -and @(Settings).Count -eq 0)
    }
}
foreach($queuedPower in @(60,75)){
    Check "60 source presend queue power $queuedPower controls the only request" {
        $r=Run-Recovery @{applied=60;current=60;queuedPower=$queuedPower}
        if($queuedPower -eq 60){Assert ($r.result.status -ceq 'simulated_completed' -and $r.result.restoreAttempted -and @(Settings).Count -eq 1)}
        else {Assert ($r.result.status -ceq 'conflict' -and -not $r.result.restoreAttempted -and @(Settings).Count -eq 0)}
    }
}
foreach($case in @(
    @{stage='Current';outcome='closed';options=@{current=80};expected=$true;writes=0;reads=1;status='simulated_completed'},
    @{stage='Current';outcome='close failed';options=@{current=80;firmwareCloseFailureAt=1};expected=$false;writes=0;reads=1;status='conflict'},
    @{stage='Current';outcome='read threw';options=@{current=80;firmwareReadFailureAt=1};expected=$null;writes=0;reads=1;status='conflict'},
    @{stage='Restored';outcome='closed';options=@{};expected=$true;writes=1;reads=2;status='simulated_completed'},
    @{stage='Restored';outcome='close failed';options=@{firmwareCloseFailureAt=2};expected=$false;writes=1;reads=2;status='failed'},
    @{stage='Restored';outcome='read threw';options=@{firmwareReadFailureAt=2};expected=$null;writes=1;reads=2;status='failed'}
)){
    Check ("firmware close fact survives observation stage and completion: "+$case.stage+' '+$case.outcome) {
        $r=Run-Recovery $case.options
        if($r.result.status -cne $case.status -or -not $r.result.evidenceComplete){throw "Unexpected result: $($r.result.status), evidence=$($r.result.evidenceComplete)"}
        if(-not $r.result.closed -or $script:peer.closed -ne 1 -or @(Settings).Count -ne $case.writes){throw 'Unexpected transport close or setting count'}
        if($script:firmwareReads -ne $case.reads){throw 'Unexpected firmware read count'}
        $stageFile=@(Get-ChildItem -LiteralPath $r.path -File -Filter ('*-'+$case.stage+'.json'))
        $finishedFile=@(Get-ChildItem -LiteralPath $r.path -File -Filter '*-Finished.json')
        if($stageFile.Count -ne 1 -or $finishedFile.Count -ne 1){throw 'Missing observation or Finished file'}
        $stageSaved=Get-Content -LiteralPath $stageFile[0].FullName -Raw|ConvertFrom-Json
        $finished=Get-Content -LiteralPath $finishedFile[0].FullName -Raw|ConvertFrom-Json
        $completion=Get-Content -LiteralPath (Join-Path $r.path 'completion.json') -Raw|ConvertFrom-Json
        foreach($observation in @($r.result.observations[$case.stage],$stageSaved.value,$finished.value.observations.($case.stage),$completion.value.observations.($case.stage))){
            if($observation.PSObject.Properties.Name -notcontains 'firmwareClosed'){throw 'Missing firmwareClosed field'}
            if(-not [object]::Equals($observation.firmwareClosed,$case.expected)){throw "Close fact mismatch: actual=$($observation.firmwareClosed), expected=$($case.expected)"}
        }
        if(-not $completion.value.closed -or $completion.value.status -cne $case.status){throw 'Completion close or status mismatch'}
        if($case.expected -ne $true -and $r.result.recovery -cne 'unconfirmed'){throw 'Unconfirmed firmware close reported restoration'}
    }
}
foreach($case in @(@{current=70},@{profileChange=$true},@{mainChange=$true},@{identityChange=1},@{identityChange=2},@{identityChange=3},@{identityChange=4},@{extraConflict=$true},@{queuedConflict=$true},@{firmwareCloseFailure=$true})){
    Check ('current or presend conflict is zero-write '+($case|ConvertTo-Json -Compress)) {
        $r=Run-Recovery $case
        Assert ($r.result.status -cne 'simulated_completed');Assert (-not $r.result.restoreAttempted);Assert (@(Settings).Count -eq 0)
    }.GetNewClosure()
}
foreach($case in @(@{cancelAtCurrent=$true},@{cancelBeforeSend=$true})){
    Check ('cancel before write '+($case|ConvertTo-Json -Compress)) {
        $r=Run-Recovery $case
        Assert ($r.result.status -ceq 'cancelled');Assert (-not $r.result.restoreAttempted);Assert (@(Settings).Count -eq 0)
    }.GetNewClosure()
}
Check 'cancel after request still completes fixed restoration observation' {
    $r=Run-Recovery @{cancelAfterWrite=$true}
    Assert $r.result.cancelled;Assert $r.result.restoreAttempted;Assert ($r.result.recovery -ceq 'observed_original')
    Assert ($script:firmwareReads -eq 2 -and @(Settings).Count -eq 1)
}
foreach($case in @(@{writeFailure=$true},@{failRestored=$true},@{postWriteConflict=$true},@{closeFailure=$true})){
    Check ('after-write uncertainty never succeeds or retries '+($case|ConvertTo-Json -Compress)) {
        $r=Run-Recovery $case
        Assert ($r.result.status -ceq 'failed');Assert ($r.result.recovery -ceq 'unconfirmed')
        Assert (@(Settings).Count -eq 1)
    }.GetNewClosure()
}
Check 'initialization error closes once and saves safe error fields' {
    $r=Run-Recovery @{initFailure=$true}
    Assert ($r.result.status -ceq 'failed');Assert ($script:peer.closed -eq 1)
    Assert ($r.result.errors.Count -gt 0)
    $json=Get-ChildItem -LiteralPath $r.path -File -Filter '*.json' | Get-Content -Raw
    Assert (($json -join '') -notmatch 'never-log-secret|offline-user|secret-connect-message')
}
Check 'evidence belongs to check id and never upgrades eligibility' {
    $r=Run-Recovery
    $saved=Get-Content -LiteralPath (Join-Path $r.path 'completion.json') -Raw | ConvertFrom-Json
    Assert ($saved.checkId -ceq $r.checkId -and $saved.sourceRunId -ceq '11111111-1111-4111-8111-111111111111')
    Assert (-not $saved.value.FormalEligible -and -not $saved.value.ConcurrencyVerified -and -not $saved.value.recoveryConfirmed)
    Assert ($r.path -like '*evidence*')
    Assert (@(Get-ChildItem -LiteralPath $r.path -Filter '*-profile.bin').Count -eq 2)
}
Check 'protocol error retains its script filename and line in completion' {
    $r=Run-Recovery @{initFailure=$true}
    $saved=Get-Content -LiteralPath (Join-Path $r.path 'completion.json') -Raw|ConvertFrom-Json
    $protocol=@($saved.value.errors|Where-Object category -eq 'initialization_failed')
    Assert ($protocol.Count -eq 1)
    Assert ($protocol[0].scriptFile -ceq 'RecoverySession.Tests.ps1' -and $protocol[0].lineNumber -gt 0)
    foreach($errorInfo in $saved.value.errors){
        Assert ($errorInfo.scriptFile -is [string] -and $errorInfo.lineNumber -is [long])
        Assert (-not [IO.Path]::IsPathRooted($errorInfo.scriptFile))
    }
}
foreach($name in @('000001-Current.json','000002-BeforeRestoreRequest.json')){
    Check "evidence failure before setting refuses the only write: $name" {
        $r=Run-Recovery @{blockEvidence=$name}
        Assert (-not $r.result.evidenceComplete -and -not $r.result.restoreAttempted)
        Assert ($r.result.status -ceq 'failed' -and @(Settings).Count -eq 0)
        Assert ([IO.File]::ReadAllText((Join-Path $r.path $name)) -ceq 'preserved-evidence')
    }.GetNewClosure()
}
Check 'protocol evidence failure preserves physical close but prevents success' {
    $r=Run-Recovery @{blockEvidence='000004-Protocol.json'}
    Assert ($r.result.status -ceq 'failed' -and -not $r.result.evidenceComplete)
    Assert ($r.result.closed -and $script:peer.closed -eq 1 -and @(Settings).Count -eq 1)
    $saved=Get-Content -LiteralPath (Join-Path $r.path 'completion.json') -Raw|ConvertFrom-Json
    Assert ($saved.value.closed -and -not $saved.value.evidenceComplete)
}
foreach($current in @(75,80)){
    Check "Finished save failure returns and saves failed status from current $current" {
        $name=if($current -eq 75){'000005-Finished.json'}else{'000003-Finished.json'}
        $expectedWrites=if($current -eq 75){1}else{0}
        $r=Run-Recovery @{current=$current;blockEvidence=$name}
        Assert ($r.result.status -ceq 'failed' -and -not $r.result.evidenceComplete)
        $expectedRecovery=if($current -eq 80){'observed_original_without_restore'}else{'observed_original'}
        Assert ($r.result.recovery -ceq $expectedRecovery)
        Assert ($r.result.closed -and $script:peer.closed -eq 1 -and @(Settings).Count -eq $expectedWrites)
        $saved=Get-Content -LiteralPath (Join-Path $r.path 'completion.json') -Raw|ConvertFrom-Json
        Assert ($saved.value.status -ceq 'failed' -and -not $saved.value.evidenceComplete)
        Assert ($saved.value.closed -and $saved.value.recovery -ceq $expectedRecovery)
        Assert (@($saved.value.errors|Where-Object { $_.stage -ceq 'Finished' -and $_.category -ceq 'evidence_write_failed' }).Count -eq 1)
        Assert ([IO.File]::ReadAllText((Join-Path $r.path $name)) -ceq 'preserved-evidence')
    }
}
Check 'completion save failure never overwrites a previous file or succeeds' {
    $r=Run-Recovery @{blockEvidence='completion.json'}
    Assert ($r.result.status -ceq 'failed' -and -not $r.result.evidenceComplete)
    Assert ($r.result.closed -and @(Settings).Count -eq 1)
    Assert ([IO.File]::ReadAllText((Join-Path $r.path 'completion.json')) -ceq 'preserved-evidence')
}
Check 'recovery still works when scripts are loaded inside a launch function' {
    function Launch-TestRecovery {
        . (Join-Path $PSScriptRoot 'RecoverySession.ps1')
        $script:GcuRecoveryChecks=Join-Path $PSScriptRoot ('evidence/recovery-nested-'+[Guid]::NewGuid().ToString('N'))
        Run-Recovery
    }
    $r=Launch-TestRecovery
    Assert ($r.result.status -ceq 'simulated_completed' -and $r.result.closed)
    Assert (@(Settings).Count -eq 1 -and $script:firmwareReads -eq 2)
}
Check 'disconnect send failure retains the successful physical close and error location' {
    $r=Run-Recovery @{disconnectFailure=$true}
    Assert ($r.result.status -ceq 'failed' -and $r.result.recovery -ceq 'unconfirmed')
    Assert ($r.result.closed -and $script:peer.closed -eq 1 -and @(Settings).Count -eq 1)
    $saved=Get-Content -LiteralPath (Join-Path $r.path 'completion.json') -Raw|ConvertFrom-Json
    $errorInfo=@($saved.value.errors|Where-Object stage -eq 'disconnect')
    Assert ($saved.value.closed -and $errorInfo.Count -eq 1 -and $errorInfo[0].lineNumber -gt 0)
}
Check 'initialization close failure never retries close or reports it closed' {
    $r=Run-Recovery @{initFailure=$true;closeFailure=$true}
    Assert ($r.result.status -ceq 'failed' -and -not $r.result.closed)
    Assert ($script:peer.closed -eq 1 -and @(Settings).Count -eq 0)
}
Finish-Tests
