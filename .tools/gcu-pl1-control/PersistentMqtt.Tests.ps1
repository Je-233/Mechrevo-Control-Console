. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot '../gcu-readonly-state/MqttStatus.ps1')
. (Join-Path $PSScriptRoot '../gcu-readonly-state/ReadOnlyState.ps1')
. (Join-Path $PSScriptRoot 'StatusWindow.ps1')
$source=Join-Path $PSScriptRoot 'PersistentMqtt.ps1'
if(Test-Path -LiteralPath $source){. $source}
. (Join-Path $PSScriptRoot 'ProtocolTestSupport.ps1')
. (Join-Path $PSScriptRoot 'RunEvidence.ps1')
Check 'one connection carries queries and exactly one PL1 application and restore' {
    $s=Open-Fake
    $first=Invoke-GcuSessionOperation $s Query
    Assert ($first.status -ceq 'candidate_received');Assert ($first.candidate.service.fields.CPU_PL1 -eq 80)
    $null=Invoke-GcuSessionOperation $s Apply
    Assert ((Invoke-GcuSessionOperation $s Query).candidate.service.fields.CPU_PL1 -eq 75)
    $null=Invoke-GcuSessionOperation $s Restore
    $last=Invoke-GcuSessionOperation $s Query
    Assert ($last.candidate.service.fields.CPU_PL1 -eq 80)
    Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0x10}).Count -eq 1)
    Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0x82}).Count -eq 1)
    Assert (($s.trace|ConvertTo-Json -Depth 6) -notmatch 'never-log-this|offline-user')
    Close-GcuPersistentSession $s;Assert ($script:peer.closed -eq 1)
}
Check 'operation ids never reuse subscribe or another application id' {
    $s=Open-Fake;$null=Invoke-GcuSessionOperation $s Query;$null=Invoke-GcuSessionOperation $s Apply;$null=Invoke-GcuSessionOperation $s Query;$null=Invoke-GcuSessionOperation $s Restore
    $ids=@($s.trace|Where-Object kind -eq 'publish'|ForEach-Object packetId)
    Assert (($ids -join ',') -ceq '2,3,4,5')
}
Check 'repeated PUBREC completes without replaying PUBLISH' {
    $s=Open-Fake @{repeatPubrec=$true};$null=Invoke-GcuSessionOperation $s Apply
    Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0x34}).Count -eq 1)
    Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0x62}).Count -eq 2)
}
Check 'fragmented transport is parsed across byte reads' {
    $s=Open-Fake @{fragment=$true};$r=Invoke-GcuSessionOperation $s Query
    Assert ($r.status -ceq 'candidate_received')
}
Check 'wrong ack id faults the connection and prevents subsequent setting' {
    $s=Open-Fake @{badId=$true};Assert-Rejected {Invoke-GcuSessionOperation $s Apply}
    $count=$script:peer.writes.Count;Assert-Rejected {Invoke-GcuSessionOperation $s Restore}
    Assert ($script:peer.writes.Count -eq $count)
}
Check 'partial publish uncertainty is never replayed' {
    $s=Open-Fake @{failPublish=$true};Assert-Rejected {Invoke-GcuSessionOperation $s Apply}
    $count=$script:peer.writes.Count;Assert-Rejected {Invoke-GcuSessionOperation $s Apply}
    Assert ($script:peer.writes.Count -eq $count);Assert $s.applyAttempted
}
Check 'single operation shares the 25 second budget' {
    $s=Open-Fake;$script:peer.options=@{writeCost=12000;noAck=$true}
    Assert-Rejected {Invoke-GcuSessionOperation $s Query}
    Assert ($script:peer.budgets[-1] -lt 14000);Assert $s.faulted
}
Check 'queued and retained status remain evidence but cannot satisfy next query' {
    $s=Open-Fake;$script:peer.rx.Enqueue((Status-Packet 70));$script:peer.rx.Enqueue((Status-Packet 65 $true))
    $r=Invoke-GcuSessionOperation $s Query
    Assert ($r.candidate.service.fields.CPU_PL1 -eq 80);Assert ($r.observedReports.Count -eq 3)
    Assert (-not $r.requestCorrelated -and -not $r.serviceFreshnessConfirmed)
}
Check 'repeat application and restore-before-application are rejected without publishing' {
    $s=Open-Fake;Assert-Rejected {Invoke-GcuSessionOperation $s Restore}
    $null=Invoke-GcuSessionOperation $s Apply;$count=$script:peer.writes.Count
    Assert-Rejected {Invoke-GcuSessionOperation $s Apply};Assert ($script:peer.writes.Count -eq $count)
}
Check 'wait consumes status and honors cancellation without more GETSTATUS' {
    $s=Open-Fake;$script:peer.rx.Enqueue((Status-Packet 75));$script:cancelChecks=0
    $frames=@(Receive-GcuSessionWait $s 30 { $script:cancelChecks++;return ($script:cancelChecks -gt 1) })
    Assert ($frames.Count -eq 1);Assert ($frames[0].report.service.fields.CPU_PL1 -eq 75)
    Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0x34}).Count -eq 0)
}
Check 'timeout keeps any already received status evidence' {
    $s=Open-Fake;$script:peer.options.noAck=$true;$script:peer.rx.Enqueue((Status-Packet 70))
    Assert-Rejected {Invoke-GcuSessionOperation $s Query}
    Assert ($s.pendingStatus.Count -eq 1);Assert ($s.pendingStatus[0].report.service.fields.CPU_PL1 -eq 70)
}
Check 'oversized and noncanonical frame lengths are rejected before reading a body' {
    foreach($bytes in @([byte[]]@(0x30,0x81,0x80,0x04),[byte[]]@(0x30,0x80,0x00))){
        $s=Open-Fake;$script:peer.rx.Enqueue($bytes)
        Assert-Rejected {Invoke-GcuSessionOperation $s Query};Assert $s.faulted
    }
}
Check 'incomplete queued frame spanning publication cannot confirm query' {
    $s=Open-Fake;$packet=Status-Packet 70
    $script:peer.rx.Enqueue([byte[]]$packet[0..3])
    $originalWrite=$s.transport.Write
    $capturedPeer=$script:peer
    $s.transport.Write={param($bytes,$timeout)
        if($bytes[0] -eq 0x34){$capturedPeer.rx.Enqueue([byte[]]$packet[4..($packet.Length-1)])}
        & $originalWrite $bytes $timeout
    }.GetNewClosure()
    $r=Invoke-GcuSessionOperation $s Query
    Assert ($r.status -ceq 'unconfirmed');Assert ($r.observedReports.Count -eq 2)
}
Check 'setting payload contains only the fixed Action and PL1 strings' {
    $s=Open-Fake;$null=Invoke-GcuSessionOperation $s Apply
    Assert ($script:peer.lastPayload -ceq '{"Action":"SET_OPERATING_MODE_DETAIL","PL1":"75"}')
    $null=Invoke-GcuSessionOperation $s Restore
    Assert ($script:peer.lastPayload -ceq '{"Action":"SET_OPERATING_MODE_DETAIL","PL1":"80"}')
}
Check 'queued drain observes the same deadline even under a stream of status frames' {
    $s=Open-Fake;$originalRead=$s.transport.Read;$originalWrite=$s.transport.Write;$capturedPeer=$script:peer
    $extraPackets=@(1..30|ForEach-Object {Status-Packet 80 $true})
    $s.transport.Read={param($timeout)
        $chunk=& $originalRead $timeout
        if($timeout -eq 0 -and $chunk.Length){$capturedPeer.now+=10000000}
        return ,$chunk
    }.GetNewClosure()
    $s.transport.Write={param($bytes,$timeout)
        & $originalWrite $bytes $timeout
        if($bytes[0] -eq 0x62){foreach($packet in $extraPackets){$capturedPeer.rx.Enqueue($packet)}}
    }.GetNewClosure()
    Assert-Rejected {Invoke-GcuSessionOperation $s Query};Assert $s.faulted
    Assert ($s.pendingStatus.Count -gt 0)
}
Check 'coalesced queued frames do not falsely overlap a later matching candidate' {
    $s=Open-Fake;$script:peer.rx.Enqueue([byte[]]((Status-Packet 80)+(Status-Packet 80)))
    $r=Invoke-GcuSessionOperation $s Query
    Assert ($r.status -ceq 'candidate_received');Assert ($r.observedReports.Count -eq 3)
}
Check 'natural wait ends without a timeout fault' {
    $s=Open-Fake;$start=$script:peer.now
    $frames=@(Receive-GcuSessionWait $s 30 {$false})
    Assert ($frames.Count -eq 0);Assert (-not $s.faulted);Assert ($script:peer.now-$start -eq 300000000)
}
Check 'LongWorkKeepsAlive' {
    $s=Open-Fake;$start=$script:peer.now
    Assert ($script:peer.writes[0][10] -eq 0 -and $script:peer.writes[0][11] -eq 60)
    for($step=0;$step -lt 950;$step++){
        $before=$script:peer.now;$frames=@(Receive-GcuSessionStep $s)
        Assert ($frames.Count -eq 0);Assert ($script:peer.now-$before -le 1000000)
    }
    Assert ($script:peer.now-$start -ge 900000000);Assert (-not $s.faulted)
    $pings=@($s.trace|Where-Object kind -eq 'pingreq');Assert ($pings.Count -eq 3)
    $lastSend=($s.trace|Where-Object kind -eq 'subscribe').completedTick
    foreach($ping in $pings){
        Assert ($ping.startedTick-$lastSend -ge 300000000 -and $ping.startedTick-$lastSend -le 301000000)
        $lastSend=$ping.completedTick
    }
    foreach($packet in @($script:peer.writes|Where-Object {$_[0] -eq 0xC0})){Assert ([Convert]::ToHexString($packet) -ceq 'C000')}
    Assert (@($s.trace|Where-Object kind -eq 'receive_Pingresp').Count -eq 3)
    Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0x10}).Count -eq 1)
    Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0x82}).Count -eq 1)
    Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0x34}).Count -eq 0)
    Assert ($s.nextPacketId -eq 2)
}
Check 'FragmentedReadDoesNotStarveCancel' {
    $s=Open-Fake @{fragment=$true};$script:peer.rx.Enqueue((Status-Packet 75));$start=$script:peer.now
    $script:peer.budgets.Clear()
    $frames=@(Receive-GcuSessionStep $s)
    Assert ($frames.Count -eq 0);Assert ($script:peer.now-$start -eq 1000000)
    Assert ($script:peer.budgets[0] -eq 100 -and $script:peer.budgets[-1] -eq 1)
    Assert ($s.buffer.Count -gt 0 -and -not $s.faulted)
    $script:cancelChecks=0;$start=$script:peer.now
    $frames=@(Receive-GcuSessionWait $s 30 {$script:cancelChecks++;return ($script:cancelChecks -gt 1)})
    Assert ($frames.Count -eq 0);Assert ($script:cancelChecks -eq 2)
    Assert ($script:peer.now-$start -le 1000000);Assert (-not $s.faulted)
    $frames=@(for($step=0;$step -lt 10;$step++){Receive-GcuSessionStep $s 40})
    Assert ($frames.Count -eq 1);Assert ($frames[0].report.service.fields.CPU_PL1 -eq 75)
    Assert ($s.buffer.Count -eq 0)
    Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0x34}).Count -eq 0)
}
Check 'PingTimeoutFaultsWithoutReconnect' {
    $s=Open-Fake @{noPingResponse=$true}
    $script:peer.now=($s.trace|Where-Object kind -eq 'subscribe').completedTick+300000000
    $null=Receive-GcuSessionStep $s
    $ping=($s.trace|Where-Object kind -eq 'pingreq')
    $script:peer.now=$ping.completedTick+249000000;$script:peer.rx.Enqueue((Status-Packet 75))
    $frames=@(Receive-GcuSessionStep $s 99)
    Assert ($frames.Count -eq 1 -and -not $s.faulted)
    $script:peer.now=$ping.completedTick+250000000
    Assert-Rejected {Receive-GcuSessionStep $s};Assert $s.faulted
    $count=$script:peer.writes.Count
    foreach($operation in @('Query','Apply','Restore')){Assert-Rejected {Invoke-GcuSessionOperation $s $operation}}
    Assert ($script:peer.writes.Count -eq $count)
    Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0xC0}).Count -eq 1)
    Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0x34}).Count -eq 0)
    Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0x10}).Count -eq 1)
    Close-GcuPersistentSession $s;Assert ($script:peer.closed -eq 1)
}
Check 'PingResponseInterleavesWithStatus' {
    $s=Open-Fake @{noPingResponse=$true}
    $script:peer.now=($s.trace|Where-Object kind -eq 'subscribe').completedTick+300000000
    $null=Receive-GcuSessionStep $s
    $ping=($s.trace|Where-Object kind -eq 'pingreq')
    $script:peer.rx.Enqueue([byte[]]((Status-Packet 70)+@(0xD0)))
    $script:peer.rx.Enqueue([byte[]](@(0)+(Status-Packet 75)))
    $frames=@(Receive-GcuSessionStep $s)
    Assert ($frames.Count -eq 2)
    Assert (($frames.report.service.fields.CPU_PL1 -join ',') -ceq '70,75')
    Assert (@($s.trace|Where-Object kind -eq 'receive_Pingresp').Count -eq 1)
    $script:peer.now=$ping.completedTick+250000000
    $null=Receive-GcuSessionStep $s;Assert (-not $s.faulted)
    Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0x34}).Count -eq 0)
}
Check 'PendingPingBeforeQuery' {
    $s=Open-Fake @{noPingResponse=$true}
    $script:peer.now=($s.trace|Where-Object kind -eq 'subscribe').completedTick+300000000
    $null=Receive-GcuSessionStep $s
    $script:peer.rx.Enqueue((Status-Packet 70));$script:peer.rx.Enqueue([byte[]]@(0xD0,0))
    $window=Invoke-GcuSessionOperation $s Query
    Assert ($window.status -ceq 'candidate_received' -and $window.candidate.service.fields.CPU_PL1 -eq 80)
    Assert ($window.observedReports.Count -eq 2)
    $received=($s.trace|Where-Object kind -eq 'receive_Pingresp').completedTick
    $publish=@($s.trace|Where-Object kind -eq 'publish')
    Assert ($publish.Count -eq 1 -and $publish[0].packetId -eq 2 -and $publish[0].startedTick -ge $received)
    $null=Invoke-GcuSessionOperation $s Apply;$null=Invoke-GcuSessionOperation $s Restore
    Assert (($s.trace|Where-Object kind -eq 'publish'|ForEach-Object packetId) -join ',' -ceq '2,3,4')
    $count=$script:peer.writes.Count
    Assert-Rejected {Invoke-GcuSessionOperation $s Apply};Assert-Rejected {Invoke-GcuSessionOperation $s Restore}
    Assert ($script:peer.writes.Count -eq $count)
    $s=Open-Fake @{noPingResponse=$true}
    $script:peer.now=($s.trace|Where-Object kind -eq 'subscribe').completedTick+300000000
    $null=Receive-GcuSessionStep $s
    $script:peer.now=($s.trace|Where-Object kind -eq 'pingreq').completedTick+249990000
    Assert-Rejected {Invoke-GcuSessionOperation $s Query};Assert $s.faulted
    Assert (@($script:peer.writes|Where-Object {$_[0] -eq 0x34}).Count -eq 0)
}
Check 'malformed and unsolicited PINGRESP faults the session' {
    foreach($packet in @([byte[]]@(0xD0,1,0),[byte[]]@(0xD1,0),[byte[]]@(0xD0,0))){
        $s=Open-Fake @{noPingResponse=$true}
        if($packet.Length -ne 2 -or $packet[0] -ne 0xD0){
            $script:peer.now=($s.trace|Where-Object kind -eq 'subscribe').completedTick+300000000
            $null=Receive-GcuSessionStep $s
        }
        $script:peer.rx.Enqueue($packet)
        Assert-Rejected {Receive-GcuSessionStep $s};Assert $s.faulted
    }
}
Check 'heartbeat protocol trace keeps metadata without credentials or bytes' {
    $trace=@(@{kind='pingreq';packetId=0;startedTick=10L;completedTick=11L;bytes=[byte[]]@(0xC0,0);password='NEVER_SAVE_THIS'},
        @{kind='receive_Pingresp';packetId=0;startedTick=12L;completedTick=13L;receivedAtUtc='2026-12-04T00:00:00Z';payload='NEVER_SAVE_THIS'})
    $saved=ConvertTo-GcuEvidenceProjection $null Protocol $trace 'unused'
    Assert ($saved.Count -eq 2 -and $saved[0].kind -ceq 'pingreq' -and $saved[1].kind -ceq 'receive_Pingresp')
    Assert ($saved[0].completedTick -eq 11 -and $saved[1].startedTick -eq 12)
    Assert (($saved|ConvertTo-Json -Depth 6) -notmatch 'NEVER_SAVE_THIS|bytes|payload|password')
}
Check 'initialization catch exposes safe error metadata on its failed session' {
    $transport=Fake-Transport;$transport.Read={param($timeout)throw [IO.IOException]::new('NEVER_SAVE_INIT_MESSAGE')}
    $caught=$null
    try{Open-GcuPersistentSession -Transport $transport -ClientId offline -Username offline -Password secret|Out-Null}catch{$caught=$_}
    Assert ($null -ne $caught);$s=$caught.Exception.Data['GcuSession']
    Assert ($s.faulted -and $s.closed -and $s.lastError.stage -ceq 'connect')
    Assert ($s.lastError.category -ceq 'initialization_failed' -and $s.lastError.exceptionType -ceq 'System.IO.IOException')
    Assert ($s.lastError.lineNumber -gt 0 -and $s.lastError.scriptFile -notmatch '[\\/]')
    Assert ((($s.lastError.PSObject.Properties.Name|Sort-Object) -join ',') -ceq 'category,exceptionType,lineNumber,scriptFile,stage')
    Assert (($s.lastError|ConvertTo-Json) -notmatch 'NEVER_SAVE_INIT_MESSAGE|secret|password')
}
Check 'operation catch preserves safe failure stage without raw transport message' {
    $s=Open-Fake;$s.transport.Write={param($packet,$timeout)throw [IO.IOException]::new('NEVER_SAVE_WRITE_MESSAGE')}
    Assert-Rejected {Invoke-GcuSessionOperation $s Apply}
    Assert ($s.applyAttempted -and $s.lastError.stage -ceq 'apply_publish')
    Assert ($s.lastError.category -ceq 'operation_failed' -and $s.lastError.exceptionType -ceq 'System.IO.IOException')
    Assert (($s.lastError|ConvertTo-Json) -notmatch 'NEVER_SAVE_WRITE_MESSAGE')
}
Check 'receive catch and outer wait keep the first safe error location' {
    $s=Open-Fake;$s.transport.Read={param($timeout)throw [IO.IOException]::new('NEVER_SAVE_READ_MESSAGE')}
    Assert-Rejected {Receive-GcuSessionWait $s 30 {$false}}
    Assert ($s.lastError.stage -ceq 'receive' -and $s.lastError.category -ceq 'receive_failed')
    Assert ($s.lastError.exceptionType -ceq 'System.IO.IOException' -and $s.lastError.lineNumber -gt 0)
    Assert (($s.lastError|ConvertTo-Json) -notmatch 'NEVER_SAVE_READ_MESSAGE')
}
Check 'wait cancellation callback failure has a safe category' {
    $s=Open-Fake
    Assert-Rejected {Receive-GcuSessionWait $s 30 {throw [IO.IOException]::new('NEVER_SAVE_CANCEL_MESSAGE')}}
    Assert ($s.lastError.stage -ceq 'wait' -and $s.lastError.category -ceq 'wait_failed')
    Assert (($s.lastError|ConvertTo-Json) -notmatch 'NEVER_SAVE_CANCEL_MESSAGE')
}
Check 'close failure keeps one attempt and safe metadata' {
    $s=Open-Fake;$s.transport.Close={throw [IO.IOException]::new('NEVER_SAVE_CLOSE_MESSAGE')}
    Assert-Rejected {Close-GcuPersistentSession $s}
    Assert ($s.closeAttempted -and -not $s.closed -and $s.lastError.stage -ceq 'close')
    Assert ($s.lastError.category -ceq 'close_failed' -and $s.lastError.exceptionType -ceq 'System.IO.IOException')
    Assert (($s.lastError|ConvertTo-Json) -notmatch 'NEVER_SAVE_CLOSE_MESSAGE')
    $before=$script:peer.writes.Count;Assert-Rejected {Close-GcuPersistentSession $s};Assert ($script:peer.writes.Count -eq $before)
}
Check 'disconnect write failure still closes and retains its safe error stage' {
    $s=Open-Fake;$s.transport.Write={param($packet,$timeout)throw [IO.IOException]::new('NEVER_SAVE_DISCONNECT_MESSAGE')}
    Assert-Rejected {Close-GcuPersistentSession $s}
    Assert ($s.closed -and $script:peer.closed -eq 1 -and $s.lastError.stage -ceq 'disconnect')
    Assert (($s.lastError|ConvertTo-Json) -notmatch 'NEVER_SAVE_DISCONNECT_MESSAGE')
}
Finish-Tests
