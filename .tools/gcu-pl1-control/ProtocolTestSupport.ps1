function Status-Packet([int]$Pl1=80,[bool]$Retained=$false){
    $json='{"OperatingMode":"1","OfficeProfileIndex":"0","GamingProfileIndex":"0","TurboProfileIndex":"0","ProfileName":"Mode1_Profile1","CPU_PL1":"'+$Pl1+'","CPU_PL1Minimum":"10","CPU_PL1Maximum":"80","CPU_PL2":"80","CPU_PL2Minimum":"10","CPU_PL2Maximum":"80","CPU_PL4":"165","CPU_PL4Minimum":"10","CPU_PL4Maximum":"165","CPU_AmdSPL":"55","CPU_AmdSPPT":"55"}'
    New-GcuMqttPacket $(if($Retained){0x31}else{0x30}) ([byte[]]((ConvertTo-GcuMqttString 'Fan/Status')+[Text.Encoding]::UTF8.GetBytes($json)))
}
function Fake-Transport([hashtable]$Options=@{}){
    $script:peer=@{now=[long]10000;rx=[Collections.Generic.Queue[object]]::new();writes=[Collections.Generic.List[byte[]]]::new();budgets=[Collections.Generic.List[int]]::new();closed=0;pl1=80;options=$Options;lastId=0;lastPayload=''}
    return @{
        Clock={return [long]$script:peer.now};Utc={return [DateTimeOffset]::new(2026,12,4,0,0,0,[TimeSpan]::Zero).AddTicks($script:peer.now)}
        Read={param($timeout)
            $script:peer.budgets.Add($timeout)
            if($script:peer.rx.Count){
                $chunk=[byte[]]$script:peer.rx.Dequeue();$script:peer.now+=10000
                if($script:peer.options.fragment -and $chunk.Length -gt 1){
                    $tail=[byte[]]$chunk[1..($chunk.Length-1)]
                    $queue=[Collections.Generic.Queue[object]]::new();$queue.Enqueue($tail)
                    foreach($queued in $script:peer.rx){$queue.Enqueue($queued)};$script:peer.rx=$queue
                    return ,([byte[]]@($chunk[0]))
                }
                return ,$chunk
            }
            $script:peer.now+=[long]$timeout*10000
            return ,([byte[]]@())
        }
        Write={param([byte[]]$packet,$timeout)
            $script:peer.budgets.Add($timeout);$script:peer.writes.Add($packet.Clone());$script:peer.now+=10000
            if($script:peer.options.writeCost){$script:peer.now+=[long]$script:peer.options.writeCost*10000}
            $offset=1;do{$part=$packet[$offset];$offset++}while($part -band 128)
            switch($packet[0]){
                0x10 {$script:peer.rx.Enqueue([byte[]]@(0x20,2,0,0))}
                0x82 {$script:peer.rx.Enqueue([byte[]]@(0x90,3,0,1,0))}
                0xC0 {if(-not $script:peer.options.noPingResponse){$script:peer.rx.Enqueue([byte[]]@(0xD0,0))}}
                0x34 {
                    $topicLength=[int]$packet[$offset]*256+$packet[$offset+1];$idAt=$offset+2+$topicLength
                    $id=[int]$packet[$idAt]*256+$packet[$idAt+1];$script:peer.lastId=$id
                    $payload=[Text.Encoding]::UTF8.GetString($packet,$idAt+2,$packet.Length-$idAt-2);$script:peer.lastPayload=$payload
                    if($script:peer.options.failPublish){throw 'synthetic write failure'}
                    if($script:peer.options.noAck){break}
                    $ackId=if($script:peer.options.badId){$id+1}else{$id}
                    $script:peer.rx.Enqueue([byte[]]@(0x50,2,($ackId -shr 8),($ackId -band 255)))
                    if($script:peer.options.repeatPubrec){$script:peer.rx.Enqueue([byte[]]@(0x50,2,($id -shr 8),($id -band 255)))}
                }
                0x62 {
                    $id=[int]$packet[$offset]*256+$packet[$offset+1]
                    if($script:peer.options.repeatPubrec -and $script:peer.rx.Count){break}
                    $script:peer.rx.Enqueue([byte[]]@(0x70,2,($id -shr 8),($id -band 255)))
                    $request=$script:peer.lastPayload|ConvertFrom-Json
                    if($request.Action -ceq 'GETSTATUS'){$script:peer.rx.Enqueue((Status-Packet $script:peer.pl1))}
                    else{$script:peer.pl1=[int]$request.PL1}
                }
            }
        }
        Close={$script:peer.closed++}
    }
}
function Open-Fake([hashtable]$Options=@{}){Open-GcuPersistentSession -Transport (Fake-Transport $Options) -ClientId 'offline-id' -Username 'offline-user' -Password 'never-log-this'}
