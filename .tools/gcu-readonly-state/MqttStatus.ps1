#Requires -Version 7.5
function ConvertTo-GcuMqttString {
    param([string]$Value, [switch]$Binary)
    $data=[Text.UTF8Encoding]::new($false,$true).GetBytes($Value)
    if ($data.Length -gt 65535 -or (-not $Binary -and $Value.IndexOf([char]0) -ge 0)) { throw 'MQTT invalid field' }
    return ,([byte[]](@([byte]($data.Length -shr 8),[byte]($data.Length -band 255))+$data))
}
function New-GcuMqttPacket {
    param([byte]$Header, [byte[]]$Body)
    if ($Body.Length -gt 65536) { throw 'MQTT oversized packet' }
    $remaining=$Body.Length; $length=[Collections.Generic.List[byte]]::new()
    do {
        $part=$remaining -band 127; $remaining=$remaining -shr 7
        if ($remaining) { $part=$part -bor 128 }; $length.Add([byte]$part)
    } while ($remaining)
    return ,([byte[]](@($Header)+$length.ToArray()+$Body))
}
function New-GcuConnectPacket {
    param([string]$ClientId, [string]$Username, [string]$Password)
    $body=[byte[]]((ConvertTo-GcuMqttString 'MQTT')+@(4,0xC2,0,60)+(ConvertTo-GcuMqttString $ClientId)+(ConvertTo-GcuMqttString $Username)+(ConvertTo-GcuMqttString $Password -Binary))
    return ,(New-GcuMqttPacket 0x10 $body)
}
function Read-GcuMqttBytes {
    param([IO.Stream]$Stream, [int]$Count, [Diagnostics.Stopwatch]$Clock)
    $data=[byte[]]::new($Count); $offset=0
    while ($offset -lt $Count) {
        $left=25000-$Clock.ElapsedMilliseconds
        if ($left -le 0) { throw 'MQTT deadline' }
        if ($Stream.CanTimeout) { $Stream.ReadTimeout=[int]$left }
        $read=$Stream.Read($data,$offset,$Count-$offset)
        if ($read -eq 0) { throw 'MQTT truncated frame' }; $offset+=$read
    }
    return ,$data
}
function Read-GcuMqttFrame {
    param([IO.Stream]$Stream, [Diagnostics.Stopwatch]$Clock)
    $header=(Read-GcuMqttBytes $Stream 1 $Clock)[0]
    if ($header -notin @(0x20,0x90,0x30,0x31,0x50,0x70)) { throw 'MQTT unexpected header' }
    $length=0
    for ($n=0; $n -lt 4; $n++) {
        $part=(Read-GcuMqttBytes $Stream 1 $Clock)[0]; $length+=($part -band 127) -shl (7*$n)
        if (($part -band 128) -eq 0) {
            if ($n -gt 0 -and ($part -band 127) -eq 0) { throw 'MQTT noncanonical length' }; break
        }
        if ($n -eq 3) { throw 'MQTT invalid length' }
    }
    if ($length -gt 65536) { throw 'MQTT oversized frame' }
    $body=Read-GcuMqttBytes $Stream $length $Clock
    if ($header -eq 0x20) {
        if ($length -ne 2 -or $body[0] -ne 0 -or $body[1] -gt 5) { throw 'MQTT invalid CONNACK' }
        return [pscustomobject]@{Kind='Connack';Code=[int]$body[1]}
    }
    if ($header -eq 0x90) {
        if ($length -ne 3 -or $body[0] -ne 0 -or $body[1] -ne 1 -or $body[2] -notin @(0,128)) { throw 'MQTT invalid SUBACK' }
        return [pscustomobject]@{Kind='Suback';Code=[int]$body[2]}
    }
    if ($header -in @(0x50,0x70)) {
        if ($length -ne 2 -or $body[0] -ne 0 -or $body[1] -ne 2) { throw 'MQTT invalid QoS2 acknowledgement' }
        return [pscustomobject]@{Kind=$(if ($header -eq 0x50) {'Pubrec'} else {'Pubcomp'})}
    }
    if ($length -lt 2) { throw 'MQTT missing topic' }
    $topicLength=([int]$body[0]*256)+$body[1]; $start=2+$topicLength
    if ($start -ge $length) { throw 'MQTT invalid topic length' }
    $utf=[Text.UTF8Encoding]::new($false,$true)
    try { $topic=$utf.GetString($body,2,$topicLength); $json=$utf.GetString($body,$start,$length-$start) } catch { throw 'MQTT invalid UTF8' }
    if ($topic -cne 'Fan/Status') { throw 'MQTT unexpected topic' }
    if (-not $json.TrimStart().StartsWith('{')) { throw 'MQTT status must be an object' }
    try { $obj=ConvertFrom-Json -InputObject $json -DateKind String -ErrorAction Stop } catch { throw 'MQTT invalid status JSON' }
    $mode=$obj.PSObject.Properties['OperatingMode']
    if ($null -eq $mode) { throw 'MQTT missing OperatingMode' }
    $v=$mode.Value
    if ($null -ne $v -and (($v -isnot [string] -and $v -isnot [ValueType]) -or [string]$v -cnotmatch '^[012]$')) { throw 'MQTT invalid OperatingMode' }
    $modeValue=$null; if ($null -ne $v) { $modeValue=[int]$v }
    $out=[ordered]@{Kind='Status';OperatingMode=$modeValue;ReceivedAtUtc=[DateTimeOffset]::UtcNow;Retained=($header -eq 0x31)}
    $profileName=$obj.PSObject.Properties['ProfileName']
    if ($null -ne $profileName) {
        $v=$profileName.Value
        if ($null -ne $v -and $v -isnot [string]) { throw 'MQTT invalid ProfileName' }
        $out['ProfileName']=$v
    }
    $boost=$obj.PSObject.Properties['FanBoostEnable']
    if ($null -ne $boost) {
        $v=$boost.Value; $out['FanBoostEnable']=$null
        if ($v -is [bool]) { $out['FanBoostEnable']=$v }
        elseif ($null -ne $v) {
            if (($v -isnot [string] -and $v -isnot [ValueType]) -or [string]$v -cnotmatch '^[01]$') { throw 'MQTT invalid FanBoostEnable' }
            $out['FanBoostEnable']=([int]$v -eq 1)
        }
    }
    foreach ($name in @('GamingProfileIndex','OfficeProfileIndex','TurboProfileIndex','GPU_CoreClockOffset','GPU_CoreClockOffsetMaximum','GPU_CoreClockOffsetMinimum','CPU_PL1','CPU_PL1Maximum','CPU_PL1Minimum','CPU_PL2','CPU_PL2Maximum','CPU_PL2Minimum','CPU_PL4','CPU_PL4Maximum','CPU_PL4Minimum','CPU_AmdSPL','CPU_AmdSPPT')) {
        $property=$obj.PSObject.Properties[$name]
        if ($null -eq $property) { continue }
        $v=$property.Value
        if ($v -is [string]) {
            $integer=0
            if ($v -cnotmatch '\A[+-]?[0-9]+\z' -or -not [int]::TryParse($v,[Globalization.NumberStyles]::AllowLeadingSign,[Globalization.CultureInfo]::InvariantCulture,[ref]$integer)) { throw 'MQTT invalid optional integer status' }
            $v=$integer
        }
        if ($null -ne $v -and (($v -isnot [int] -and $v -isnot [long]) -or $v -lt [int]::MinValue -or $v -gt [int]::MaxValue)) { throw 'MQTT invalid optional integer status' }
        $out[$name]=$null; if ($null -ne $v) { $out[$name]=[int]$v }
    }
    return [pscustomobject]$out
}
function Get-GcuMqttStep {
    param([string]$Phase, $Frame)
    $next=$Phase; $packet=$null; $record=$false
    if ($Frame.Kind -ceq 'Status' -and $Phase -in @('Suback','Pubrec','Pubcomp','Status')) { $record=($Phase -cne 'Suback' -or $Frame.Retained) }
    else {
        switch -CaseSensitive ("$Phase/$($Frame.Kind)") {
            'Connack/Connack' {
                if ($Frame.Code -ne 0) { throw 'MQTT authentication refused' }
                $next='Suback'; $packet=New-GcuMqttPacket 0x82 ([byte[]](@(0,1)+(ConvertTo-GcuMqttString 'Fan/Status')+@(0)))
            }
            'Suback/Suback' {
                if ($Frame.Code -ne 0) { throw 'MQTT subscription refused' }
                $next='Pubrec'; $packet=New-GcuMqttPacket 0x34 ([byte[]]((ConvertTo-GcuMqttString 'Fan/Control')+@(0,2)+[Text.Encoding]::UTF8.GetBytes('{"Action":"GETSTATUS"}')))
            }
            'Pubrec/Pubrec' { $next='Pubcomp'; $packet=[byte[]]@(0x62,2,0,2) }
            'Pubcomp/Pubrec' { $packet=[byte[]]@(0x62,2,0,2) }
            'Pubcomp/Pubcomp' { $next='Status' }
            default { throw 'MQTT unexpected protocol phase' }
        }
    }
    return [pscustomobject]@{Phase=$next;Packet=$packet;RecordStatus=$record;UsableStatus=($record -and $Phase -cne 'Suback' -and -not $Frame.Retained -and $null -ne $Frame.OperatingMode)}
}
function Invoke-GcuStatusOnce {
    param([string]$ClientId, [string]$Username, [string]$Password)
    $ErrorActionPreference='Stop'
    $result=[ordered]@{Authenticated=$false;ConnackCode=$null;QueryHandshakeCompleted=$false;ReceivedAtUtc=$null;Retained=$null;OperatingMode=$null}
    $clock=[Diagnostics.Stopwatch]::StartNew(); $client=$null; $stream=$null
    try {
        if ([string]::IsNullOrEmpty($ClientId)) { throw 'MQTT missing ClientId' }
        $packet=New-GcuConnectPacket $ClientId $Username $Password
        $client=[Net.Sockets.TcpClient]::new(); $pending=$client.BeginConnect('127.0.0.1',13688,$null,$null); $wait=$pending.AsyncWaitHandle
        try {
            if (-not $wait.WaitOne([int][Math]::Max(1,25000-$clock.ElapsedMilliseconds))) { throw 'MQTT deadline' }
            $client.EndConnect($pending)
        } finally { $wait.Dispose() }
        $stream=$client.GetStream(); $phase='Connack'; $hasStatus=$false
        while (-not ($result.QueryHandshakeCompleted -and $hasStatus)) {
            if ($null -ne $packet) {
                $left=25000-$clock.ElapsedMilliseconds; if ($left -le 0) { throw 'MQTT deadline' }
                $stream.WriteTimeout=[int]$left; $stream.Write($packet,0,$packet.Length)
            }
            $frame=Read-GcuMqttFrame $stream $clock
            if ($phase -ceq 'Connack' -and $frame.Kind -ceq 'Connack') { $result.ConnackCode=$frame.Code }
            $step=Get-GcuMqttStep $phase $frame
            if ($phase -ceq 'Connack') { $result.Authenticated=$true }
            if ($step.RecordStatus -and (-not $hasStatus -or $step.UsableStatus)) {
                $result.ReceivedAtUtc=$frame.ReceivedAtUtc; $result.Retained=$frame.Retained; $result.OperatingMode=$frame.OperatingMode
                foreach ($name in @('FanBoostEnable','GamingProfileIndex','OfficeProfileIndex','TurboProfileIndex','GPU_CoreClockOffset','GPU_CoreClockOffsetMaximum','GPU_CoreClockOffsetMinimum','CPU_PL1','CPU_PL1Maximum','CPU_PL1Minimum','CPU_PL2','CPU_PL2Maximum','CPU_PL2Minimum','CPU_PL4','CPU_PL4Maximum','CPU_PL4Minimum','ProfileName','CPU_AmdSPL','CPU_AmdSPPT')) {
                    $result.Remove($name); if ($null -ne $frame.PSObject.Properties[$name]) { $result[$name]=$frame.$name }
                }
            }
            $hasStatus=$hasStatus -or $step.UsableStatus; $phase=$step.Phase; $packet=$step.Packet
            if ($phase -ceq 'Status') { $result.QueryHandshakeCompleted=$true }
        }
    } catch {
        # 原始异常可能包含收到的正文，仅返回已经确认的白名单字段。
    } finally {
        if ($null -ne $stream) {
            try { $stream.WriteTimeout=100; $stream.Write([byte[]]@(0xE0,0),0,2) } catch {}
        }
        if ($null -ne $client) { $client.Dispose() }; $clock.Stop()
    }
    return [pscustomobject]$result
}

