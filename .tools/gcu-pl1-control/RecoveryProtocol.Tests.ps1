. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'PersistentMqtt.ps1')
. (Join-Path $PSScriptRoot 'ProtocolTestSupport.ps1')
function Recovery-Source {
    $source=[pscustomobject]@{runId=[Guid]'6eba6d12-7037-4f37-b131-64d72b4d8ccc';identity='offline-instance';baseline=@{pl1=80};applied=@{pl1=75};files=@()}
    $source.PSTypeNames.Insert(0,'Gcu.VerifiedRecoverySource');return $source
}
function Recovery-Current($Source) {
    $current=[pscustomobject]@{source=$Source;classification='applied';observation=[pscustomobject]@{valid=$true}}
    $current.PSTypeNames.Insert(0,'Gcu.RecoveryCurrent');return $current
}
function Open-RecoveryFake([hashtable]$Options=@{}) {
    $source=Recovery-Source
    $session=Open-GcuRecoverySession -Transport (Fake-Transport $Options) -ClientId 'offline-id' -Username 'offline-user' -Password 'never-log-this' -Source $source
    $script:peer.pl1=75
    return [pscustomobject]@{session=$session;source=$source;current=(Recovery-Current $source)}
}
Check 'unverified source is rejected before connecting' {
    Assert ($null -ne (Get-Command Open-GcuRecoverySession -ErrorAction SilentlyContinue))
    $transport=Fake-Transport
    $source=Recovery-Source;$source.PSTypeNames.Remove('Gcu.VerifiedRecoverySource')|Out-Null
    Assert-Rejected {Open-GcuRecoverySession -Transport $transport -ClientId offline -Username offline -Password secret -Source $source}
    Assert ($script:peer.writes.Count -eq 0 -and $script:peer.closed -eq 0)
}
Check 'recovery connects once and allows four queries around one fixed80 without Apply' {
    $f=Open-RecoveryFake;$s=$f.session
    1..2|ForEach-Object {Assert ((Invoke-GcuSessionOperation $s Query).candidate.service.fields.CPU_PL1 -eq 75)}
    $null=Invoke-GcuIndependentRestore -Session $s -Current $f.current -BeforeSend {$true}
    Assert ($script:peer.lastPayload -ceq '{"Action":"SET_OPERATING_MODE_DETAIL","PL1":"80"}')
    Assert ($s.restoreAttempted -and -not $s.applyAttempted)
    1..2|ForEach-Object {Assert ((Invoke-GcuSessionOperation $s Query).candidate.service.fields.CPU_PL1 -eq 80)}
    Assert (@($s.trace|Where-Object kind -eq 'connect').Count -eq 1)
    Assert (@($s.trace|Where-Object kind -eq 'subscribe').Count -eq 1)
    Assert (($s.trace|Where-Object kind -eq 'publish'|ForEach-Object packetId) -join ',' -ceq '2,3,4,5,6')
    Close-GcuPersistentSession $s;Assert ($script:peer.closed -eq 1)
}
Check 'recovery session refuses normal Apply and Restore even if apply flag is forged' {
    $f=Open-RecoveryFake;$s=$f.session;$before=$script:peer.writes.Count
    Assert-Rejected {Invoke-GcuSessionOperation $s Apply}
    $s.applyAttempted=$true;Assert-Rejected {Invoke-GcuSessionOperation $s Restore};$s.applyAttempted=$false
    Assert ($script:peer.writes.Count -eq $before)
    Assert ((Invoke-GcuSessionOperation $s Query).candidate.service.fields.CPU_PL1 -eq 75)
}
Check 'normal session cannot use independent restore or bypass the ordinary restore guard' {
    Assert ($null -ne (Get-Command Invoke-GcuIndependentRestore -ErrorAction SilentlyContinue))
    $s=Open-Fake;$source=Recovery-Source;$current=Recovery-Current $source;$before=$script:peer.writes.Count
    Assert-Rejected {Invoke-GcuIndependentRestore -Session $s -Current $current -BeforeSend {$true}}
    Assert-Rejected {Invoke-GcuSessionOperation $s Restore}
    Assert ($script:peer.writes.Count -eq $before -and -not $s.applyAttempted -and -not $s.restoreAttempted)
    $null=Invoke-GcuSessionOperation $s Apply;$null=Invoke-GcuSessionOperation $s Restore
    Assert ($script:peer.pl1 -eq 80)
}
Check 'shared exchange cannot send independent80 without the matching Current' {
    $f=Open-RecoveryFake;$before=$script:peer.writes.Count
    Assert-Rejected {Invoke-GcuSessionExchange -Session $f.session -Operation IndependentRestore -BeforeSend {$true}}
    Assert ($script:peer.writes.Count -eq $before -and -not $f.session.restoreAttempted)
    Assert-Rejected {Invoke-GcuSessionOperation -Session $f.session -Operation IndependentRestore}
}
Check 'current must carry its verified tag same source reference and applied classification' {
    foreach($change in @('tag','source','classification','observation')){
        $f=Open-RecoveryFake;$current=$f.current;$before=$script:peer.writes.Count
        switch($change){
            tag {$current.PSTypeNames.Remove('Gcu.RecoveryCurrent')|Out-Null}
            source {$current.source=Recovery-Source}
            classification {$current.classification='original'}
            observation {$current.observation=$null}
        }
        Assert-Rejected {Invoke-GcuIndependentRestore -Session $f.session -Current $current -BeforeSend {throw 'must not reach callback'}}
        Assert ($script:peer.writes.Count -eq $before -and -not $f.session.restoreAttempted)
    }
}
Check 'repeat restore never calls callback or publishes a second setting' {
    $f=Open-RecoveryFake
    $null=Invoke-GcuIndependentRestore -Session $f.session -Current $f.current -BeforeSend {$true}
    $before=$script:peer.writes.Count;$script:repeatCallback=0
    Assert-Rejected {Invoke-GcuIndependentRestore -Session $f.session -Current $f.current -BeforeSend {$script:repeatCallback++;return $true}}
    Assert ($script:peer.writes.Count -eq $before -and $script:repeatCallback -eq 0 -and -not $f.session.applyAttempted)
}
Check 'all pending buffered and queued frames reach callback before the only80 publish' {
    $f=Open-RecoveryFake;$s=$f.session
    $script:peer.rx.Enqueue((Status-Packet 75));$s.pendingStatus.Add((Read-GcuSessionFrame $s ($script:peer.now+250000000) 0))
    $s.buffer.AddRange([byte[]]((Status-Packet 75)+(Status-Packet 75)));$s.bufferStart=$script:peer.now
    $script:peer.rx.Enqueue((Status-Packet 75 $true));$script:beforeSendReceipt=$null
    $null=Invoke-GcuIndependentRestore -Session $s -Current $f.current -BeforeSend {
        param($frames)
        Assert ($frames -is [object[]] -and $frames.Count -eq 4)
        Assert (($frames.report.service.fields.CPU_PL1 -join ',') -ceq '75,75,75,75')
        Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0x34}).Count -eq 0)
        Assert ($script:peer.rx.Count -eq 0 -and $s.buffer.Count -eq 0)
        $script:beforeSendReceipt=$frames;return $true
    }
    Assert ($null -ne $script:beforeSendReceipt -and $s.pendingStatus.Count -eq 0)
    $restored=Invoke-GcuSessionOperation $s Query
    Assert ($restored.observedReports.Count -eq 1 -and $restored.candidate.service.fields.CPU_PL1 -eq 80)
}
Check 'pending ping statuses are also drained before the recovery callback' {
    $f=Open-RecoveryFake @{noPingResponse=$true};$s=$f.session
    $script:peer.now=$s.lastSentTick+300000000;$null=Receive-GcuSessionStep $s
    $script:peer.rx.Enqueue([byte[]]((Status-Packet 75)+@(0xD0,0)+(Status-Packet 75)))
    $script:pingCallbackCount=0
    $null=Invoke-GcuIndependentRestore -Session $s -Current $f.current -BeforeSend {
        param($frames)
        Assert ($null -eq $s.pingDeadline -and $frames.Count -eq 2)
        $script:pingCallbackCount++;return $true
    }
    Assert ($script:pingCallbackCount -eq 1 -and $s.pendingStatus.Count -eq 0)
}
Check 'queued conflicting PL1 prevents publish even if a later queued frame matches' {
    $f=Open-RecoveryFake;$s=$f.session
    $script:peer.rx.Enqueue([byte[]]((Status-Packet 70)+(Status-Packet 75)))
    Assert-Rejected {Invoke-GcuIndependentRestore -Session $s -Current $f.current -BeforeSend {
        param($frames)
        Assert ($frames.Count -eq 2)
        return (@($frames|Where-Object {$_.report.service.fields.CPU_PL1 -ne 75}).Count -eq 0)
    }}
    Assert (-not $s.restoreAttempted -and $s.faulted -and $s.pendingStatus.Count -eq 2)
    Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0x34}).Count -eq 0)
}
Check 'cancel false nonboolean or throwing callback stops before publish and cannot retry' {
    foreach($callback in @({$false},{'true'},{throw 'NEVER_SAVE_CALLBACK_MESSAGE'})){
        $f=Open-RecoveryFake;$s=$f.session
        Assert-Rejected {Invoke-GcuIndependentRestore -Session $s -Current $f.current -BeforeSend $callback}
        Assert ($s.faulted -and -not $s.restoreAttempted -and -not $s.applyAttempted)
        Assert ($s.lastError.stage -ceq 'independent_restore_before_send')
        Assert (($s.lastError|ConvertTo-Json) -notmatch 'NEVER_SAVE_CALLBACK_MESSAGE')
        Assert-Rejected {Invoke-GcuIndependentRestore -Session $s -Current $f.current -BeforeSend {$true}}
        Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0x34}).Count -eq 0)
    }
}
Check 'partial queued frame cannot escape prewrite conflict review' {
    $f=Open-RecoveryFake;$packet=Status-Packet 70
    $script:peer.rx.Enqueue([byte[]]$packet[0..3]);$script:partialCallback=0
    Assert-Rejected {Invoke-GcuIndependentRestore -Session $f.session -Current $f.current -BeforeSend {$script:partialCallback++;return $true}}
    Assert ($script:partialCallback -eq 0 -and -not $f.session.restoreAttempted)
    Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0x34}).Count -eq 0)
}
Check 'callback time remains inside the single operation deadline' {
    $f=Open-RecoveryFake
    Assert-Rejected {Invoke-GcuIndependentRestore -Session $f.session -Current $f.current -BeforeSend {$script:peer.now+=250000000;return $true}}
    Assert (-not $f.session.restoreAttempted -and $f.session.faulted)
    Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0x34}).Count -eq 0)
}
Check 'postpublish75 remains pending and is visible to Restored instead of being erased' {
    $f=Open-RecoveryFake;$s=$f.session;$write=$s.transport.Write;$capturedPeer=$script:peer
    $s.transport.Write={param($bytes,$timeout)
        & $write $bytes $timeout
        if($bytes[0] -eq 0x34){$capturedPeer.rx.Enqueue((Status-Packet 75))}
        if($bytes[0] -eq 0x62){$capturedPeer.rx.Enqueue((Status-Packet 80))}
    }.GetNewClosure()
    $script:peer.rx.Enqueue((Status-Packet 75))
    $window=Invoke-GcuIndependentRestore -Session $s -Current $f.current -BeforeSend {param($frames) Assert ($frames.Count -eq 1);return $true}
    Assert (($s.pendingStatus.report.service.fields.CPU_PL1 -join ',') -ceq '75,80')
    Assert (($window.observedReports.service.fields.CPU_PL1 -join ',') -ceq '75,80')
    $s.transport.Write=$write
    $restored=Invoke-GcuSessionOperation $s Query
    Assert (($restored.observedReports.service.fields.CPU_PL1 -join ',') -ceq '75,80,80')
    Assert (@($restored.observedReports|Where-Object {$_.service.fields.CPU_PL1 -ne 80}).Count -eq 1)
}
Check 'failure after publish keeps only postpublish observations and never retries80' {
    $f=Open-RecoveryFake @{noAck=$true};$s=$f.session;$write=$s.transport.Write;$capturedPeer=$script:peer
    $script:peer.rx.Enqueue((Status-Packet 75))
    $s.transport.Write={param($bytes,$timeout)
        & $write $bytes $timeout
        if($bytes[0] -eq 0x34){$capturedPeer.rx.Enqueue((Status-Packet 70))}
    }.GetNewClosure()
    Assert-Rejected {Invoke-GcuIndependentRestore -Session $s -Current $f.current -BeforeSend {param($frames) Assert ($frames.Count -eq 1);return $true}}
    Assert ($s.restoreAttempted -and -not $s.applyAttempted -and $s.faulted)
    Assert ($s.pendingStatus.Count -eq 1 -and $s.pendingStatus[0].report.service.fields.CPU_PL1 -eq 70)
    Assert-Rejected {Invoke-GcuIndependentRestore -Session $s -Current $f.current -BeforeSend {$true}}
    Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0x34}).Count -eq 1)
}
Check 'partial80 write is counted as attempted and is not replayed' {
    $f=Open-RecoveryFake @{failPublish=$true};$s=$f.session
    Assert-Rejected {Invoke-GcuIndependentRestore -Session $s -Current $f.current -BeforeSend {$true}}
    Assert ($s.restoreAttempted -and -not $s.applyAttempted -and $s.faulted)
    Assert-Rejected {Invoke-GcuIndependentRestore -Session $s -Current $f.current -BeforeSend {$true}}
    Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0x34}).Count -eq 1)
}
Check 'duplicate PUBREC only repeats PUBREL for the independent80' {
    $f=Open-RecoveryFake @{repeatPubrec=$true}
    $null=Invoke-GcuIndependentRestore -Session $f.session -Current $f.current -BeforeSend {$true}
    Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0x34}).Count -eq 1)
    Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0x62}).Count -eq 2)
    Assert ($script:peer.pl1 -eq 80 -and -not $f.session.applyAttempted)
}
Check 'recovery API remains callable when loaded inside the launch function' {
    function Invoke-NestedRecoveryFixture {
        . (Join-Path $PSScriptRoot 'PersistentMqtt.ps1')
        . (Join-Path $PSScriptRoot 'ProtocolTestSupport.ps1')
        $f=Open-RecoveryFake
        $null=Invoke-GcuIndependentRestore -Session $f.session -Current $f.current -BeforeSend {$true}
        Close-GcuPersistentSession $f.session
        return $f.session
    }
    $s=Invoke-NestedRecoveryFixture
    Assert ($s.closed -and $s.restoreAttempted -and -not $s.applyAttempted)
}
Finish-Tests
