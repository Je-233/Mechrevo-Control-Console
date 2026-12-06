#Requires -Version 7.5
. (Join-Path $PSScriptRoot '../gcu-readonly-state/MqttStatus.ps1')
. (Join-Path $PSScriptRoot '../gcu-readonly-state/ReadOnlyState.ps1')
. (Join-Path $PSScriptRoot 'StatusWindow.ps1')

function Set-GcuSessionSafeError($Session,[string]$Stage,[string]$Category,[Management.Automation.ErrorRecord]$Failure){
    if($null -ne $Session.lastError){return}
    $Session.lastError=[pscustomobject]@{
        stage=$Stage;category=$Category;exceptionType=$Failure.Exception.GetType().FullName
        scriptFile=[IO.Path]::GetFileName($Failure.InvocationInfo.ScriptName);lineNumber=$Failure.InvocationInfo.ScriptLineNumber
    }
}

function Get-GcuSessionBudget($Session,[long]$Deadline){
    $remaining=$Deadline-[long](& $Session.transport.Clock)
    if($remaining -le 0){throw 'Protocol operation deadline.'}
    return [int][Math]::Min(25000,[Math]::Ceiling($remaining/10000.0))
}

function Write-GcuSessionPacket($Session,[byte[]]$Packet,[long]$Deadline,[string]$Kind,[int]$PacketId=0){
    $start=[long](& $Session.transport.Clock);$utc=& $Session.transport.Utc
    $Session.trace.Add([pscustomobject]@{kind=$Kind;packetId=$PacketId;startedTick=$start;startedAtUtc=$utc;completedTick=$null;completedAtUtc=$null})
    $trace=$Session.trace[$Session.trace.Count-1]
    & $Session.transport.Write $Packet (Get-GcuSessionBudget $Session $Deadline)|Out-Null
    $trace.completedTick=[long](& $Session.transport.Clock);$trace.completedAtUtc=& $Session.transport.Utc
    $Session.lastSentTick=$trace.completedTick
    $null=Get-GcuSessionBudget $Session $Deadline
}

function Read-GcuSessionFrame($Session,[long]$Deadline,[int]$PollMilliseconds=25000,[switch]$YieldAtDeadline){
    while($true){
        $remaining=$Deadline-[long](& $Session.transport.Clock)
        if($remaining -le 0){if($YieldAtDeadline){return $null};throw 'Protocol operation deadline.'}
        $bytes=$Session.buffer
        if($bytes.Count -ge 2){
            $length=0;$offset=1;$completeLength=$false
            for($index=0;$index -lt 4 -and $offset -lt $bytes.Count;$index++){
                $part=$bytes[$offset];$offset++;$length+=($part -band 127) -shl (7*$index)
                if(($part -band 128) -eq 0){if($index -gt 0 -and ($part -band 127) -eq 0){throw 'Noncanonical MQTT length.'};$completeLength=$true;break}
                if($index -eq 3){throw 'Invalid MQTT length.'}
            }
            if($length -gt 65536){throw 'Oversized MQTT frame.'}
            if($completeLength -and $bytes.Count -ge $offset+$length){
                $start=$Session.bufferStart;$end=[long](& $Session.transport.Clock)
                $header=$bytes[0];$body=[byte[]]::new($length)
                if($length){$bytes.CopyTo($offset,$body,0,$length)}
                $bytes.RemoveRange(0,$offset+$length)
                if($bytes.Count){$Session.bufferStart=$end}
                $frame=[pscustomobject]@{kind=$null;code=0;packetId=0;report=$null;startedTick=$start;completedTick=$end;retained=$false;duplicate=$false;complete=$true}
                switch($header){
                    0x20 {if($length -ne 2 -or $body[0] -ne 0 -or $body[1] -gt 5){throw 'Invalid CONNACK.'};$frame.kind='Connack';$frame.code=[int]$body[1]}
                    0x90 {if($length -ne 3 -or $body[2] -notin @(0,128)){throw 'Invalid SUBACK.'};$frame.kind='Suback';$frame.packetId=[int]$body[0]*256+$body[1];$frame.code=[int]$body[2]}
                    0xD0 {
                        if($length -ne 0 -or $null -eq $Session.pingDeadline -or $end -ge $Session.pingDeadline){throw 'Invalid or late PINGRESP.'}
                        $frame.kind='Pingresp';$Session.pingDeadline=$null
                    }
                    {$_ -in @(0x50,0x70)} {if($length -ne 2){throw 'Invalid QoS2 acknowledgement.'};$frame.kind=if($header -eq 0x50){'Pubrec'}else{'Pubcomp'};$frame.packetId=[int]$body[0]*256+$body[1]}
                    {$_ -in @(0x30,0x31)} {
                        $stream=[IO.MemoryStream]::new((New-GcuMqttPacket $header $body),$false)
                        try {$state=Read-GcuMqttFrame $stream ([Diagnostics.Stopwatch]::StartNew())}finally{$stream.Dispose()}
                        $frame.kind='Status';$frame.retained=$state.Retained
                        $frame.report=ConvertTo-GcuReadOnlyReport -State $state -Replay
                    }
                    default {throw 'Unexpected MQTT packet.'}
                }
                $Session.trace.Add([pscustomobject]@{kind=('receive_'+$frame.kind);packetId=$frame.packetId;startedTick=$start;completedTick=$end;receivedAtUtc=(& $Session.transport.Utc)})
                return $frame
            }
        }
        $remaining=$Deadline-[long](& $Session.transport.Clock)
        if($remaining -le 0){if($YieldAtDeadline){return $null};throw 'Protocol operation deadline.'}
        $timeout=if($PollMilliseconds -eq 0){0}else{[Math]::Min($PollMilliseconds,[Math]::Ceiling($remaining/10000.0))}
        $readStart=[long](& $Session.transport.Clock)
        $chunk=& $Session.transport.Read ([int]$timeout)
        if($null -eq $chunk){throw 'Transport ended.'}
        if($chunk -isnot [byte[]]){throw 'Transport must return bytes.'}
        if($chunk.Length -eq 0){if($PollMilliseconds -eq 0){$null=Get-GcuSessionBudget $Session $Deadline};return $null}
        if($Session.buffer.Count -eq 0){$Session.bufferStart=$readStart}
        $Session.buffer.AddRange($chunk)
        if(-not $YieldAtDeadline){$null=Get-GcuSessionBudget $Session $Deadline}
    }
}

function Open-GcuPersistentSession {
    param([Parameter(Mandatory)][hashtable]$Transport,[Parameter(Mandatory)][string]$ClientId,[Parameter(Mandatory)][string]$Username,[Parameter(Mandatory)][string]$Password,[ValidateSet(60,75)][int]$ApplyPl1=75)
    foreach($name in @('Read','Write','Clock','Utc','Close')){if($Transport[$name] -isnot [scriptblock]){throw 'Missing transport callback.'}}
    $session=[pscustomobject]@{
        transport=$Transport;buffer=[Collections.Generic.List[byte]]::new();bufferStart=[long]0;nextPacketId=2
        trace=[Collections.Generic.List[object]]::new();pendingStatus=[Collections.Generic.List[object]]::new()
        lastSentTick=[long]0;pingDeadline=$null
        applyAttempted=$false;restoreAttempted=$false;faulted=$false;closed=$false;closeAttempted=$false
        recoveryOnly=$false;recoverySource=$null;lastError=$null;applyPl1=$ApplyPl1
    }
    $stage='connect'
    try {
        $deadline=[long](& $Transport.Clock)+250000000
        Write-GcuSessionPacket $session (New-GcuConnectPacket $ClientId $Username $Password) $deadline 'connect'
        $frame=Read-GcuSessionFrame $session $deadline
        if($null -eq $frame -or $frame.kind -cne 'Connack' -or $frame.code -ne 0){throw 'MQTT authentication not confirmed.'}
        $stage='subscribe'
        $subscribe=New-GcuMqttPacket 0x82 ([byte[]](@(0,1)+(ConvertTo-GcuMqttString 'Fan/Status')+@(0)))
        Write-GcuSessionPacket $session $subscribe $deadline 'subscribe' 1
        do {
            $frame=Read-GcuSessionFrame $session $deadline
            if($null -eq $frame){$null=Get-GcuSessionBudget $session $deadline;continue}
            if($frame.kind -ceq 'Status'){$session.pendingStatus.Add($frame);continue}
            if($frame.kind -cne 'Suback' -or $frame.packetId -ne 1 -or $frame.code -ne 0){throw 'MQTT subscription not confirmed.'}
            break
        }while($true)
        return $session
    } catch {
        Set-GcuSessionSafeError $session $stage 'initialization_failed' $_
        $session.faulted=$true
        $session.closeAttempted=$true
        try {& $Transport.Close|Out-Null;$session.closed=$true}catch{}
        $error=[InvalidOperationException]::new('Persistent session initialization failed.')
        $error.Data['GcuSession']=$session
        throw $error
    }
}

function Open-GcuRecoverySession {
    param([Parameter(Mandatory)][hashtable]$Transport,[Parameter(Mandatory)][string]$ClientId,[Parameter(Mandatory)][string]$Username,[Parameter(Mandatory)][string]$Password,[Parameter(Mandatory)]$Source)
    if($Source.PSTypeNames -cnotcontains 'Gcu.VerifiedRecoverySource'){throw 'Verified recovery source required.'}
    $session=Open-GcuPersistentSession -Transport $Transport -ClientId $ClientId -Username $Username -Password $Password
    $session.recoveryOnly=$true;$session.recoverySource=$Source
    return $session
}

function Invoke-GcuSessionOperation {
    param([Parameter(Mandatory)]$Session,[Parameter(Mandatory)][ValidateSet('Query','Apply','Restore')][string]$Operation,[scriptblock]$BeforeSend)
    Invoke-GcuSessionExchange -Session $Session -Operation $Operation -BeforeSend $BeforeSend
}

function Invoke-GcuIndependentRestore {
    param([Parameter(Mandatory)]$Session,[Parameter(Mandatory)]$Current,[Parameter(Mandatory)][scriptblock]$BeforeSend)
    Invoke-GcuSessionExchange -Session $Session -Operation IndependentRestore -Current $Current -BeforeSend $BeforeSend
}

function Invoke-GcuSessionExchange {
    param([Parameter(Mandatory)]$Session,[Parameter(Mandatory)][ValidateSet('Query','Apply','Restore','IndependentRestore')][string]$Operation,$Current,[scriptblock]$BeforeSend)
    if($Session.closed -or $Session.faulted){throw 'Session unavailable.'}
    if($Session.recoveryOnly -and $Operation -in @('Apply','Restore')){throw 'Normal settings forbidden in recovery session.'}
    if($Operation -eq 'IndependentRestore'){
        if(-not $Session.recoveryOnly -or $Current.PSTypeNames -cnotcontains 'Gcu.RecoveryCurrent' -or
            -not [object]::ReferenceEquals($Current.source,$Session.recoverySource) -or $Current.classification -cne 'applied' -or $null -eq $Current.observation){
            throw 'Matching recovery current required.'
        }
        if($Session.restoreAttempted -or $null -eq $BeforeSend){throw 'Independent restore unavailable or already attempted.'}
    }
    if(($Operation -eq 'Apply' -and $Session.applyAttempted) -or ($Operation -eq 'Restore' -and (-not $Session.applyAttempted -or $Session.restoreAttempted))){throw 'Setting attempt already used or out of order.'}
    $frames=[Collections.Generic.List[object]]::new()
    foreach($frame in $Session.pendingStatus){$frames.Add($frame)};$Session.pendingStatus.Clear()
    $deadline=[long](& $Session.transport.Clock)+250000000
    $operationStage=if($Operation -eq 'IndependentRestore'){'independent_restore'}else{$Operation.ToLowerInvariant()}
    $stage=$operationStage+'_drain'
    try {
        while($null -ne $Session.pingDeadline){
            $poll=[Math]::Min(100,(Get-GcuSessionBudget $Session $deadline))
            Receive-GcuSessionStep $Session $poll | ForEach-Object {$frames.Add($_)}
        }
        do {
            $queued=Read-GcuSessionFrame $Session $deadline 0
            if($null -ne $queued){if($queued.kind -cne 'Status'){throw 'Unexpected queued acknowledgement.'};$frames.Add($queued)}
        }while($null -ne $queued)
        if($Operation -ne 'Query' -and $null -ne $BeforeSend){
            if($Session.buffer.Count){throw 'Incomplete queued frame before recovery.'}
            $stage=$operationStage+'_before_send'
            $approved=& $BeforeSend ($frames.ToArray())
            if($Operation -ne 'IndependentRestore' -and $approved -is [bool] -and -not $approved){return $false}
            if($approved -isnot [bool] -or -not $approved){throw 'Setting send not approved.'}
            $null=Get-GcuSessionBudget $Session $deadline
            $frames.Clear()
        }
        $id=$Session.nextPacketId
        if($id -gt 65535){throw 'Packet identifiers exhausted.'};$Session.nextPacketId++
        $request=if($Operation -eq 'Query'){'{"Action":"GETSTATUS"}'}elseif($Operation -eq 'Apply'){'{"Action":"SET_OPERATING_MODE_DETAIL","PL1":"'+$Session.applyPl1+'"}'}else{'{"Action":"SET_OPERATING_MODE_DETAIL","PL1":"80"}'}
        $packet=New-GcuMqttPacket 0x34 ([byte[]]((ConvertTo-GcuMqttString 'Fan/Control')+@([byte]($id -shr 8),[byte]($id -band 255))+[Text.Encoding]::UTF8.GetBytes($request)))
        if($Operation -eq 'Apply'){$Session.applyAttempted=$true};if($Operation -in @('Restore','IndependentRestore')){$Session.restoreAttempted=$true}
        $stage=$operationStage+'_publish'
        Write-GcuSessionPacket $Session $packet $deadline 'publish' $id
        $stage=$operationStage+'_handshake'
        $sent=[long](& $Session.transport.Clock);$phase='Pubrec';$handshake=$false
        while($true){
            $frame=Read-GcuSessionFrame $Session $deadline
            if($null -eq $frame){$null=Get-GcuSessionBudget $Session $deadline;continue}
            if($frame.kind -ceq 'Status'){$frames.Add($frame)}
            elseif($frame.packetId -ne $id){throw 'Acknowledgement id mismatch.'}
            elseif($frame.kind -ceq 'Pubrec' -and $phase -in @('Pubrec','Pubcomp')){
                Write-GcuSessionPacket $Session ([byte[]]@(0x62,2,($id -shr 8),($id -band 255))) $deadline 'pubrel' $id;$phase='Pubcomp'
            }elseif($frame.kind -ceq 'Pubcomp' -and $phase -ceq 'Pubcomp'){$handshake=$true;$phase='Finished'}
            else {throw 'Unexpected acknowledgement phase.'}
            if($handshake){
                $window=Select-GcuStatusWindow -Frames $frames.ToArray() -QuerySentTick $sent -DeadlineTick $deadline
                if($Operation -ne 'Query' -or $null -ne $window.candidate){break}
            }
        }
        $stage=$operationStage+'_trailing'
        do {
            $extra=Read-GcuSessionFrame $Session $deadline 0
            if($null -ne $extra){if($extra.kind -cne 'Status'){throw 'Unexpected trailing acknowledgement.'};$frames.Add($extra)}
        }while($null -ne $extra)
        $window=Select-GcuStatusWindow -Frames $frames.ToArray() -QuerySentTick $sent -DeadlineTick $deadline
        if($Operation -ne 'Query'){foreach($frame in $frames){$Session.pendingStatus.Add($frame)}}
        return $window
    } catch {
        Set-GcuSessionSafeError $Session $stage 'operation_failed' $_
        foreach($frame in $frames){$Session.pendingStatus.Add($frame)}
        $Session.faulted=$true;throw 'Persistent operation unconfirmed.'
    }
}

function Receive-GcuSessionStep {
    param([Parameter(Mandatory)]$Session,[ValidateRange(1,100)][int]$PollMilliseconds=100)
    if($Session.closed -or $Session.faulted){throw 'Session unavailable.'}
    $deadline=[long](& $Session.transport.Clock)+[long]$PollMilliseconds*10000
    try {
        foreach($frame in $Session.pendingStatus){Write-Output $frame};$Session.pendingStatus.Clear()
        while([long](& $Session.transport.Clock) -lt $deadline){
            $now=[long](& $Session.transport.Clock)
            if($null -ne $Session.pingDeadline){
                if($now -ge $Session.pingDeadline){throw 'MQTT ping deadline.'}
            }elseif($now-$Session.lastSentTick -ge 300000000){
                # A poll ending yields control; it is not a heartbeat send timeout.
                Write-GcuSessionPacket $Session ([byte[]]@(0xC0,0)) ($now+250000000) 'pingreq'
                $Session.pingDeadline=$Session.lastSentTick+250000000
            }
            $readDeadline=if($null -ne $Session.pingDeadline){[Math]::Min($deadline,$Session.pingDeadline)}else{$deadline}
            $frame=Read-GcuSessionFrame $Session $readDeadline $PollMilliseconds -YieldAtDeadline
            if($null -ne $frame){
                if($frame.kind -ceq 'Status'){Write-Output $frame}
                elseif($frame.kind -cne 'Pingresp'){throw 'Unexpected packet while waiting.'}
            }
        }
        if($null -ne $Session.pingDeadline -and [long](& $Session.transport.Clock) -ge $Session.pingDeadline){throw 'MQTT ping deadline.'}
    } catch {Set-GcuSessionSafeError $Session 'receive' 'receive_failed' $_;$Session.faulted=$true;throw 'Persistent receive unconfirmed.'}
}

function Receive-GcuSessionWait {
    param([Parameter(Mandatory)]$Session,[Parameter(Mandatory)][ValidateSet(30)][int]$Seconds,[Parameter(Mandatory)][scriptblock]$Cancelled)
    if($Session.closed -or $Session.faulted){throw 'Session unavailable.'}
    $deadline=[long](& $Session.transport.Clock)+[long]$Seconds*10000000
    try {
        foreach($frame in $Session.pendingStatus){Write-Output $frame};$Session.pendingStatus.Clear()
        while([long](& $Session.transport.Clock) -lt $deadline -and -not (& $Cancelled)){
            $poll=[Math]::Min(100,[Math]::Ceiling(($deadline-[long](& $Session.transport.Clock))/10000.0))
            Receive-GcuSessionStep $Session $poll
        }
    } catch {Set-GcuSessionSafeError $Session 'wait' 'wait_failed' $_;$Session.faulted=$true;throw 'Persistent wait unconfirmed.'}
}

function Close-GcuPersistentSession {
    param([Parameter(Mandatory)]$Session)
    if($Session.closed){return}
    if($Session.closeAttempted){throw 'Previous session close failed.'}
    $Session.closeAttempted=$true
    try {
        if(-not $Session.faulted){& $Session.transport.Write ([byte[]]@(0xE0,0)) 100|Out-Null}
    }catch {
        Set-GcuSessionSafeError $Session 'disconnect' 'close_failed' $_
        throw 'Persistent disconnect unconfirmed.'
    }finally {
        try {& $Session.transport.Close|Out-Null;$Session.closed=$true}
        catch {Set-GcuSessionSafeError $Session 'close' 'close_failed' $_;throw 'Persistent close unconfirmed.'}
    }
}
