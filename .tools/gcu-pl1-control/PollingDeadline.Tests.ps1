$ErrorActionPreference='Stop'
$tool=$PSScriptRoot
. (Join-Path $tool 'TestSupport.ps1')
. (Join-Path $tool 'PersistentMqtt.ps1')
. (Join-Path $tool 'ProtocolTestSupport.ps1')
function Deadline-Session([long[]]$Ticks){
    $s=Open-Fake
    $clock=@{calls=0;ticks=$Ticks}
    $s.transport.Clock={
        $index=[Math]::Min($clock.calls,$clock.ticks.Count-1);$clock.calls++
        return $clock.ticks[$index]
    }.GetNewClosure()
    $s.transport.Read={param($timeout)return ,([byte[]]@())}
    return $s
}
Check 'poll crossing deadline between loop guard and budget yields without fault' {
    $s=Deadline-Session ([long[]]@(0,0,0,999999,1000000))
    $frames=@(Receive-GcuSessionStep $s)
    Assert ($frames.Count -eq 0 -and -not $s.faulted)
}
Check 'poll crossing deadline while calculating read timeout yields without fault' {
    $s=Deadline-Session ([long[]]@(0,0,0,0,999999,1000000))
    $frames=@(Receive-GcuSessionStep $s)
    Assert ($frames.Count -eq 0 -and -not $s.faulted)
}
Check 'expired poll retains a partial MQTT frame' {
    $s=Deadline-Session ([long[]]@(0,0,0,999999,1000000))
    $s.buffer.Add(0x30)
    $frames=@(Receive-GcuSessionStep $s)
    Assert ($frames.Count -eq 0 -and -not $s.faulted -and $s.buffer.Count -eq 1 -and $s.buffer[0] -eq 0x30)
}
Check 'strict operation deadline still rejects instead of silently yielding' {
    $s=Deadline-Session ([long[]]@(1000000))
    Assert-Rejected {Read-GcuSessionFrame $s 1000000}
}
Check 'ping deadline still faults even when poll would yield' {
    $s=Deadline-Session ([long[]]@(1000000));$s.pingDeadline=1000000
    Assert-Rejected {Receive-GcuSessionStep $s}
    Assert $s.faulted
}
Check 'transport EOF still faults an active poll' {
    $s=Deadline-Session ([long[]]@(0))
    $s.transport.Read={param($timeout)return $null}
    Assert-Rejected {Receive-GcuSessionStep $s}
    Assert $s.faulted
}
Finish-Tests
