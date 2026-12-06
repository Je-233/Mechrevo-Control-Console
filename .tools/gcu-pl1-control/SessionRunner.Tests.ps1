. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'ProfileSnapshot.ps1')
. (Join-Path $PSScriptRoot 'PersistentMqtt.ps1')
. (Join-Path $PSScriptRoot 'ProtocolTestSupport.ps1')
$source=Join-Path $PSScriptRoot 'SessionRunner.ps1'
if(Test-Path -LiteralPath $source){. $source}
$script:GcuEvidenceResults=Join-Path $PSScriptRoot ('evidence/sessionrunner-'+[Guid]::NewGuid().ToString('N'))
function Run-Session([hashtable]$Options=@{},[scriptblock]$CpuWork){
    $script:runnerOptions=$Options;$script:identityReads=0;$script:snapshotReads=0;$script:firmwareReads=0
    $script:queueInjected=$false;$script:drainArmed=$false
    $script:runId=[Guid]::NewGuid();$script:runPath=Join-Path $script:GcuEvidenceResults $script:runId.ToString('N')
    $transport=Fake-Transport $Options
    if($Options.cancelBeforeSend){
        $originalRead=$transport.Read;$marker=Join-Path $script:runPath 'cancel.request';$capturedOptions=$Options
        $transport.Read={param($timeout)
            if($capturedOptions.drainArmed -and $timeout -eq 0){[IO.File]::WriteAllBytes($marker,[byte[]]@());$capturedOptions.drainArmed=$false}
            & $originalRead $timeout
        }.GetNewClosure()
    }
    if($Options.initCloseFailure){
        $transport.Write={param($bytes,$timeout)$script:peer.writes.Add($bytes);throw 'synthetic initialization write failure'}
        $transport.Close={$script:peer.closed++;throw 'synthetic close failure'}
    }
    if($Options.closeFailure){
        $transport.Close={$script:peer.closed++;throw [IO.IOException]::new('NEVER_SAVE_CLOSE_DETAIL')}
    }
    if($Options.statusBeforeQueryFailure){
        $originalWrite=$transport.Write;$capturedPeer=$script:peer;$packet=Status-Packet 70
        $transport.Write={param($bytes,$timeout)
            & $originalWrite $bytes $timeout
            if($bytes[0] -eq 0x34){$capturedPeer.rx.Clear();$capturedPeer.rx.Enqueue($packet)}
        }.GetNewClosure()
    }
    if($Options.cancelDuringWait){
        $originalRead=$transport.Read;$marker=Join-Path $script:runPath 'cancel.request'
        $transport.Read={param($timeout)
            if($timeout -eq 100 -and -not [IO.File]::Exists($marker)){[IO.File]::WriteAllBytes($marker,[byte[]]@())}
            & $originalRead $timeout
        }.GetNewClosure()
    }
    $kind=if($Options.field){'field_diagnostic'}else{'offline_simulation'}
    Invoke-GcuSessionRun -InputKind $kind -Transport $transport -RunId $script:runId -ClientId 'offline-id' -Username 'offline-user' -Password 'never-log-this' -CpuWork $CpuWork `
        -ReadIdentity {
            $script:identityReads++
            $target=if($script:runnerOptions.beforeOperation -eq 'Restore'){3}else{1}
            if($script:snapshotReads -eq $target -and -not $script:queueInjected -and ($script:runnerOptions.queueField -or $script:runnerOptions.cancelBeforeSend -or $script:runnerOptions.identityBeforeSend)){
                $script:queueInjected=$true
                if($script:runnerOptions.blockPending){
                    $file=if($script:runnerOptions.beforeOperation -eq 'Restore'){'000006-RestorePending0.json'}else{'000003-ApplyPending0.json'}
                    [IO.File]::WriteAllText((Join-Path $script:runPath $file),'pending-sentinel')
                }
                if($script:runnerOptions.cancelBeforeSend){$script:runnerOptions.drainArmed=$true}
                if($script:runnerOptions.queueField){
                    $packet=Status-Packet $script:peer.pl1
                    $offset=1;do{$part=$packet[$offset];$offset++}while($part -band 128)
                    $topicLength=[int]$packet[$offset]*256+$packet[$offset+1]
                    $json=[Text.Encoding]::UTF8.GetString($packet,($offset+2+$topicLength),($packet.Length-$offset-2-$topicLength))|ConvertFrom-Json
                    $json.($script:runnerOptions.queueField)=$script:runnerOptions.queueValue
                    $conflict=New-GcuMqttPacket 0x30 ([byte[]]((ConvertTo-GcuMqttString 'Fan/Status')+[Text.Encoding]::UTF8.GetBytes(($json|ConvertTo-Json -Compress))))
                    $packets=[Collections.Generic.List[byte[]]]::new();$packets.Add($conflict)
                    if($script:runnerOptions.thenMatching){$packets.Add($packet)}
                    foreach($queued in $packets){
                        switch($script:runnerOptions.queueSource){
                            'buffered' {$context.session.bufferStart=$script:peer.now;$context.session.buffer.AddRange($queued)}
                            'pending' {
                                $script:peer.rx.Enqueue($queued)
                                $frame=Read-GcuSessionFrame $context.session ($script:peer.now+250000000) 0
                                $context.session.pendingStatus.Add($frame)
                            }
                            default {$script:peer.rx.Enqueue($queued)}
                        }
                    }
                }
            }elseif($script:queueInjected -and $script:runnerOptions.identityBeforeSend -and $script:snapshotReads -eq $target){return 'other'}
            if(($script:runnerOptions.changeIdentity -and $script:identityReads -gt 4) -or ($script:runnerOptions.transientIdentity -and $script:identityReads -eq 3)){return 'other'}
            return 'synthetic-instance'
        } `
        -ReadSnapshot {
            $script:snapshotReads++
            if($script:runnerOptions.cancelAtSnapshot -eq $script:snapshotReads){[IO.File]::WriteAllBytes((Join-Path $script:runPath 'cancel.request'),[byte[]]@())}
            if($script:runnerOptions.blockLog -eq $script:snapshotReads){
                $file=if($script:snapshotReads -eq 1){'000002-BeforeApply.json'}else{'000003-Applied.json'}
                [IO.File]::WriteAllText((Join-Path $script:runPath $file),'preserved-sentinel')
            }
            if($script:runnerOptions.blockProtocol -and $script:snapshotReads -eq 4){[IO.File]::WriteAllText((Join-Path $script:runPath '000007-Protocol.json'),'protocol-sentinel')}
            Snapshot $script:peer.pl1
        } `
        -ReadFirmware {$script:firmwareReads++;if($script:runnerOptions.failFirmware -eq $script:firmwareReads){throw 'synthetic firmware failure'};[pscustomobject]@{values=@($script:peer.pl1,80,165);closed=$true}}
}
function Assert-SessionErrorEvidence($Run,[string]$Stage,[string]$Category,[string]$ExceptionType){
    $finished=Get-ChildItem -LiteralPath $Run.path -Filter '*-Finished.json'|Get-Content -Raw|ConvertFrom-Json
    $completion=Get-Content -LiteralPath (Join-Path $Run.path 'completion.json') -Raw|ConvertFrom-Json
    foreach($value in @($Run.result,$finished.value,$completion.value)){
        $failure=$value.sessionError
        if($null -eq $failure){throw 'sessionError is missing'}
        Assert ((($failure.PSObject.Properties.Name|Sort-Object) -join ',') -ceq 'category,exceptionType,lineNumber,scriptFile,stage')
        Assert ($failure.stage -ceq $Stage -and $failure.category -ceq $Category -and $failure.exceptionType -ceq $ExceptionType)
        Assert ($failure.scriptFile -ceq 'SessionRunner.Tests.ps1' -and $failure.lineNumber -gt 0)
        Assert ($failure.lineNumber -eq $Run.result.sessionError.lineNumber)
    }
    foreach($file in Get-ChildItem -LiteralPath $Run.path -File -Filter '*.json'){
        Assert ([IO.File]::ReadAllText($file.FullName) -notmatch 'NEVER_SAVE_|never-log-this|offline-user')
    }
}
foreach($operation in @('Apply','Restore')){
    foreach($field in @('OperatingMode','GamingProfileIndex','CPU_PL2','CPU_PL1')){
        foreach($thenMatching in @($false,$true)){
            Check "$operation drained $field conflict thenMatching=$thenMatching blocks SET and latches conflict" {
                $value=switch($field){OperatingMode {'2'} GamingProfileIndex {'1'} CPU_PL2 {'79'} CPU_PL1 {'70'}}
                $run=Run-Session @{beforeOperation=$operation;queueField=$field;queueValue=$value;thenMatching=$thenMatching}
                $settings=@($script:peer.writes|Where-Object {$_[0] -eq 0x34 -and [Text.Encoding]::UTF8.GetString($_).Contains('SET_OPERATING_MODE_DETAIL')})
                $expected=if($operation -eq 'Apply'){0}else{1}
                if(-not $script:queueInjected -or $settings.Count -ne $expected){throw "injected=$script:queueInjected SET=$($settings.Count) expected=$expected status=$($run.result.status) errors=$($run.result.errors -join ',')"}
                if($run.result.status -cne 'conflict'){throw "status=$($run.result.status) errors=$($run.result.errors -join ',')"}
                if($expected){Assert ([Text.Encoding]::UTF8.GetString($settings[0]).Contains('"PL1":"75"'))}
            }
        }
    }
    foreach($source in @('buffered','pending')){
        Check "$operation $source conflict followed by matching frame still blocks SET" {
            $run=Run-Session @{beforeOperation=$operation;queueSource=$source;queueField='CPU_PL2';queueValue='79';thenMatching=$true}
            $settings=@($script:peer.writes|Where-Object {$_[0] -eq 0x34 -and [Text.Encoding]::UTF8.GetString($_).Contains('SET_OPERATING_MODE_DETAIL')})
            Assert ($script:queueInjected -and $settings.Count -eq $(if($operation -eq 'Apply'){0}else{1}))
            Assert ($run.result.status -ceq 'conflict')
        }
    }
    Check "$operation identity change immediately before SET is latched" {
        $run=Run-Session @{beforeOperation=$operation;identityBeforeSend=$true;field=$true}
        $settings=@($script:peer.writes|Where-Object {$_[0] -eq 0x34 -and [Text.Encoding]::UTF8.GetString($_).Contains('SET_OPERATING_MODE_DETAIL')})
        Assert ($settings.Count -eq $(if($operation -eq 'Apply'){0}else{1}))
        Assert ($run.result.status -ceq 'conflict')
    }
    Check "$operation cancellation during drain preserves zero Apply or conditional Restore" {
        $run=Run-Session @{beforeOperation=$operation;cancelBeforeSend=$true}
        $settings=@($script:peer.writes|Where-Object {$_[0] -eq 0x34 -and [Text.Encoding]::UTF8.GetString($_).Contains('SET_OPERATING_MODE_DETAIL')})
        Assert ($script:queueInjected -and $settings.Count -eq $(if($operation -eq 'Apply'){0}else{2}))
        Assert (Test-Path -LiteralPath (Join-Path $run.path 'cancel.request'))
        if($operation -eq 'Apply'){Assert (-not $run.result.applyAttempted -and $run.result.status -ceq 'cancelled')}
        if($operation -eq 'Restore'){Assert ($run.result.recovery -ceq 'observed_original')}
    }
    Check "$operation matching drain permits exactly 75 then 80" {
        $run=Run-Session @{beforeOperation=$operation;queueField='CPU_PL2';queueValue='80';thenMatching=$true}
        $settings=@($script:peer.writes|Where-Object {$_[0] -eq 0x34 -and [Text.Encoding]::UTF8.GetString($_).Contains('SET_OPERATING_MODE_DETAIL')})
        Assert ($settings.Count -eq 2 -and $run.result.status -ceq 'simulated_completed')
        Assert ([Text.Encoding]::UTF8.GetString($settings[0]).Contains('"PL1":"75"'))
        Assert ([Text.Encoding]::UTF8.GetString($settings[1]).Contains('"PL1":"80"'))
    }
}
Check 'matching Apply drain with ApplyPending0 evidence failure sends no 75 and fails without attempt' {
    $r=Run-Session @{beforeOperation='Apply';queueField='CPU_PL2';queueValue='80';blockPending=$true}
    $apply=@($script:peer.writes|Where-Object {$_[0] -eq 0x34 -and [Text.Encoding]::UTF8.GetString($_).Contains('SET_OPERATING_MODE_DETAIL') -and [Text.Encoding]::UTF8.GetString($_).Contains('"PL1":"75"')})
    Assert ($script:queueInjected -and $r.result.observations.ApplyPending0.valid)
    Assert ('record:ApplyPending0' -cin $r.result.errors)
    Assert ([IO.File]::ReadAllText((Join-Path $r.path '000003-ApplyPending0.json')) -ceq 'pending-sentinel')
    if($apply.Count -ne 0 -or $r.result.applyAttempted -or $r.result.evidenceComplete -or $r.result.status -cne 'failed'){
        throw "75 PUBLISH=$($apply.Count) applyAttempted=$($r.result.applyAttempted) evidenceComplete=$($r.result.evidenceComplete) status=$($r.result.status)"
    }
}
Check 'matching Restore drain with evidence failure retains conditional restore and reports failure' {
    $r=Run-Session @{beforeOperation='Restore';queueField='CPU_PL2';queueValue='80';blockPending=$true}
    $settings=@($script:peer.writes|Where-Object {$_[0] -eq 0x34 -and [Text.Encoding]::UTF8.GetString($_).Contains('SET_OPERATING_MODE_DETAIL')})
    Assert ('record:RestorePending0' -cin $r.result.errors)
    Assert ($settings.Count -eq 2 -and $r.result.applyAttempted -and $r.result.restoreAttempted)
    Assert ([Text.Encoding]::UTF8.GetString($settings[0]).Contains('"PL1":"75"'))
    Assert ([Text.Encoding]::UTF8.GetString($settings[1]).Contains('"PL1":"80"'))
    Assert ($r.result.recovery -ceq 'observed_original' -and -not $r.result.evidenceComplete -and $r.result.status -ceq 'failed')
}
Check 'field diagnostic source stays separate from simulation and formal recovery' {
    $r=Run-Session @{field=$true}
    Assert ($r.result.inputKind -ceq 'field_diagnostic');Assert ($r.result.status -ceq 'diagnostic_completed')
    $saved=Get-Content -LiteralPath (Join-Path $r.path 'completion.json') -Raw|ConvertFrom-Json
    Assert ($saved.value.inputKind -ceq 'field_diagnostic' -and $saved.value.status -ceq 'diagnostic_completed')
    Assert (-not $saved.value.FormalEligible -and -not $saved.value.ConcurrencyVerified -and -not $saved.value.recoveryConfirmed)
}
Check 'complete byte protocol run saves four groups and exact raw snapshots' {
    $r=Run-Session
    Assert ($r.result.status -ceq 'simulated_completed');Assert ($script:snapshotReads -eq 4 -and $script:firmwareReads -eq 4)
    $publish=@($script:peer.writes|Where-Object {$_[0] -eq 0x34})
    Assert ($publish.Count -eq 10);Assert ($script:peer.closed -eq 1)
    $completion=Get-Content -LiteralPath (Join-Path $r.path 'completion.json') -Raw|ConvertFrom-Json
    Assert ($completion -ne $null);Assert (Test-Path -LiteralPath (Join-Path $r.path 'started.once'))
    $raw=@(Get-ChildItem -LiteralPath $r.path -File|Where-Object {$_.Name -match 'profile.*\.bin$|profile.*\.json$'})
    Assert ($raw.Count -ge 4)
    $json=Get-ChildItem -LiteralPath $r.path -File -Filter '*.json'|Get-Content -Raw
    Assert (($json -join '') -notmatch 'never-log-this|offline-user')
    Assert (-not $r.result.hardwareVerified -and -not $r.result.recoveryConfirmed)
}
Check 'cancel marker in application observation still restores and does not wait thirty seconds' {
    $r=Run-Session @{cancelAtSnapshot=2}
    Assert ($r.result.status -ceq 'cancelled');Assert ($r.result.restoreAttempted)
    Assert ($script:peer.now -lt 300000000)
}
Check 'cancel file appearing during protocol wait ends wait and retains conditional restore' {
    $r=Run-Session @{cancelDuringWait=$true}
    Assert ($r.result.status -ceq 'cancelled');Assert ($r.result.restoreAttempted)
    Assert ($script:peer.now -lt 300000000)
}
Check 'evidence write failure before setting refuses sending without overwriting' {
    $r=Run-Session @{blockLog=1}
    Assert (-not $r.result.applyAttempted);Assert (-not $r.result.evidenceComplete)
    Assert ([IO.File]::ReadAllText((Join-Path $r.path '000002-BeforeApply.json')) -ceq 'preserved-sentinel')
}
Check 'evidence write failure after setting preserves conditional restoration and failure' {
    $r=Run-Session @{blockLog=2}
    Assert ($r.result.restoreAttempted);Assert ($r.result.status -ceq 'failed');Assert (-not $r.result.evidenceComplete)
    Assert ([IO.File]::ReadAllText((Join-Path $r.path '000003-Applied.json')) -ceq 'preserved-sentinel')
}
Check 'identity change during group blocks recovery write' {
    $r=Run-Session @{changeIdentity=$true}
    Assert ($r.result.status -ceq 'conflict');Assert (-not $r.result.restoreAttempted)
}
Check 'identity change returning to original within application group is still a conflict' {
    $r=Run-Session @{transientIdentity=$true}
    Assert ($r.result.status -ceq 'conflict');Assert (-not $r.result.restoreAttempted)
}
Check 'connection failure persists failed result and closes once' {
    $r=Run-Session @{badId=$true}
    Assert ($r.result.status -cne 'simulated_completed');Assert (-not $r.result.applyAttempted)
    Assert ($script:peer.closed -eq 1);Assert (Test-Path -LiteralPath (Join-Path $r.path 'completion.json'))
}
Check 'firmware failure keeps preceding cache snapshot and timing evidence' {
    $r=Run-Session @{failFirmware=2}
    Assert ($r.result.status -ceq 'failed');Assert ($r.result.restoreAttempted)
    Assert ($null -ne $r.result.observations.Applied.snapshot)
    Assert ($r.result.observations.Applied.before.CPU_PL1 -eq 75)
    Assert ($r.result.observations.Applied.firmware.Count -eq 0)
    $saved=Get-ChildItem -LiteralPath $r.path -Filter '*-Applied.json'|Get-Content -Raw|ConvertFrom-Json
    Assert ($saved.value.snapshot.profileSha256 -ceq $r.result.observations.Applied.snapshot.profileSha256)
    Assert ($saved.value.timings.Count -eq 3)
}
Check 'query failure retains already received status content as unconfirmed evidence' {
    $r=Run-Session @{statusBeforeQueryFailure=$true}
    Assert ($r.result.status -cne 'simulated_completed');Assert (-not $r.result.applyAttempted)
    $saved=Get-ChildItem -LiteralPath $r.path -Filter '*-Baseline.json'|Get-Content -Raw|ConvertFrom-Json
    Assert (@($saved.value.observedStates|Where-Object CPU_PL1 -eq 70).Count -gt 0)
    Assert (-not $saved.value.valid)
}
Check 'initialization close failure stays unclosed and preserves safe initialization trace' {
    $r=Run-Session @{initCloseFailure=$true}
    Assert (-not $r.result.closed);Assert ('close:failed' -cin $r.result.errors);Assert ($script:peer.closed -eq 1)
    $protocol=Get-ChildItem -LiteralPath $r.path -Filter '*-Protocol.json'|Get-Content -Raw|ConvertFrom-Json
    Assert (@($protocol.value|Where-Object kind -eq 'connect').Count -eq 1)
}
Check 'protocol logging failure does not change a successful connection close into failure' {
    $r=Run-Session @{blockProtocol=$true}
    Assert $r.result.closed;Assert (-not $r.result.evidenceComplete);Assert ($r.result.status -ceq 'failed')
    Assert ('close:failed' -cnotin $r.result.errors);Assert ($script:peer.closed -eq 1)
    Assert ([IO.File]::ReadAllText((Join-Path $r.path '000007-Protocol.json')) -ceq 'protocol-sentinel')
}
Check 'successful session writes an explicit null sessionError in both final records' {
    $r=Run-Session
    Assert ($r.result.status -ceq 'simulated_completed' -and $r.result.closed -and $r.result.evidenceComplete)
    $finished=Get-ChildItem -LiteralPath $r.path -Filter '*-Finished.json'|Get-Content -Raw|ConvertFrom-Json
    $completion=Get-Content -LiteralPath (Join-Path $r.path 'completion.json') -Raw|ConvertFrom-Json
    foreach($value in @($r.result,$finished.value,$completion.value)){
        if($null -eq $value.PSObject.Properties['sessionError']){throw 'sessionError property is missing'}
        Assert ($null -eq $value.sessionError)
    }
}
Check 'initialization exception session preserves its first safe error despite close failure' {
    $r=Run-Session @{initCloseFailure=$true}
    Assert ($r.result.status -ceq 'failed' -and -not $r.result.applyAttempted -and -not $r.result.closed)
    Assert ('close:failed' -cin $r.result.errors -and $script:peer.closed -eq 1)
    Assert-SessionErrorEvidence $r 'connect' 'initialization_failed' 'System.Management.Automation.RuntimeException'
}
Check 'standalone close failure is saved without changing the observed recovery' {
    $r=Run-Session @{closeFailure=$true}
    Assert ($r.result.status -ceq 'failed' -and -not $r.result.closed -and $r.result.evidenceComplete)
    Assert ($r.result.recovery -ceq 'observed_original' -and $r.result.restoreAttempted)
    Assert ('close:failed' -cin $r.result.errors -and $script:peer.closed -eq 1)
    Assert-SessionErrorEvidence $r 'close' 'close_failed' 'System.IO.IOException'
}
Check 'CPU work receive failure retains cancellation cleanup and the first error after close failure' {
    $r=Run-Session @{closeFailure=$true} -CpuWork {
        param($session,$run,$accept,$lastObservation)
        $session.transport.Read={param($timeout)throw [IO.IOException]::new('NEVER_SAVE_RECEIVE_DETAIL')}
        $cancelled=$false
        try {Receive-GcuSessionStep $session 100|Out-Null}
        catch {$cancelled=$true;[IO.File]::WriteAllBytes((Join-Path $run.path 'cancel.request'),[byte[]]@())}
        [pscustomobject]@{started=$true;settled=$true;cleanupConfirmed=$true;measurementCompleted=$false;cancelled=$cancelled;errors=@('worker:observation_failed');workerResult=$null}
    }
    Assert ($r.result.status -ceq 'failed' -and $r.result.applyAttempted -and -not $r.result.restoreAttempted)
    Assert ($r.result.recovery -ceq 'unconfirmed' -and -not $r.result.closed -and $r.result.evidenceComplete)
    Assert ('worker:observation_failed' -cin $r.result.errors -and 'invalid:BeforeRestore' -cin $r.result.errors -and 'close:failed' -cin $r.result.errors)
    Assert ($null -ne $r.result.observations.BeforeRestore -and -not $r.result.observations.BeforeRestore.valid)
    $completion=Get-Content -LiteralPath (Join-Path $r.path 'completion.json') -Raw|ConvertFrom-Json
    foreach($value in @($r.result,$completion.value)){
        Assert ($value.work.started -and $value.work.settled -and $value.work.cleanupConfirmed -and $value.work.cancelled -and -not $value.work.measurementCompleted)
        Assert ('worker:observation_failed' -cin $value.work.errors)
    }
    Assert (Test-Path -LiteralPath (Join-Path $r.path 'cancel.request'))
    $settings=@($script:peer.writes|Where-Object {$_[0] -eq 0x34 -and [Text.Encoding]::UTF8.GetString($_).Contains('SET_OPERATING_MODE_DETAIL')})
    Assert ($settings.Count -eq 1 -and [Text.Encoding]::UTF8.GetString($settings[0]).Contains('"PL1":"75"'))
    Assert ($script:peer.closed -eq 1)
    Assert-SessionErrorEvidence $r 'receive' 'receive_failed' 'System.IO.IOException'
}
Write-Output ('Session runner test artifacts: '+$script:GcuEvidenceResults)
Finish-Tests
