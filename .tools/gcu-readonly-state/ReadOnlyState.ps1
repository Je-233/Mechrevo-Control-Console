function ConvertTo-GcuReadOnlyReport {
    param([Parameter(Mandatory)]$State, [switch]$Replay)
    $fields=[ordered]@{}
    $names=@('OfficeProfileIndex','GamingProfileIndex','TurboProfileIndex',
        'CPU_PL1','CPU_PL1Minimum','CPU_PL1Maximum','CPU_PL2','CPU_PL2Minimum','CPU_PL2Maximum',
        'CPU_PL4','CPU_PL4Minimum','CPU_PL4Maximum')
    foreach($name in $names){$fields[$name]=$State.$name}
    $complete=$null -ne $State.OperatingMode -and @($fields.Values | Where-Object {$null -eq $_}).Count -eq 0
    $controlFieldsComplete=$true
    foreach($name in @('ProfileName','CPU_AmdSPL','CPU_AmdSPPT')){
        $fields[$name]=$State.$name
        if($null -eq $fields[$name]){$controlFieldsComplete=$false}
    }
    $code=$State.code
    if($Replay -and $code -cne 'invalid_status'){$code=if($complete){'replayed_status'}else{'partial_status'}}
    $modeName=$null; $profileIndex=$null
    if($null -ne $State.OperatingMode -and $State.OperatingMode -in @(0,1,2)){
        $modeName=@('Office','Gaming','Turbo')[$State.OperatingMode]
        $profileIndex=$fields[(@('OfficeProfileIndex','GamingProfileIndex','TurboProfileIndex')[$State.OperatingMode])]
    }
    foreach($name in @('OfficeProfileIndex','GamingProfileIndex','TurboProfileIndex')){
        if($null -ne $fields[$name] -and $fields[$name] -notin @(0,1,2,3,4)){
            $code='invalid_cached_state'; $profileIndex=$null; $complete=$false
        }
    }
    return [pscustomobject][ordered]@{
        schemaVersion=1
        inputKind=$(if($Replay){'offline_replay'}else{'service_query'})
        service=[ordered]@{
            code=$code; stateSource='official_service_cached_profile'; operatingMode=$State.OperatingMode
            modeName=$modeName; currentProfileIndex=$profileIndex; fields=$fields; fieldsComplete=$complete
            controlFieldsComplete=$controlFieldsComplete
            queryAttempted=$(if($Replay){$false}else{$State.queryAttempted})
            authenticated=$(if($Replay){$null}else{$State.authenticated})
            queryHandshakeCompleted=$(if($Replay){$null}else{$State.queryHandshakeCompleted})
            receivedAtUtc=$(if($Replay){$null}else{$State.receivedAtUtc})
            retained=$(if($Replay){$null}else{$State.retained})
            requestCorrelated=$false; hardwareFreshnessConfirmed=$false
        }
        firmware=[ordered]@{status='not_collected';values=$null;reader='GamePlFirmware.Read'}
        hardwareVerified=$false; writable=$false; recoveryConfirmed=$false
    }
}

function Get-GcuReadOnlyState {
    [CmdletBinding(DefaultParameterSetName='Replay')]
    param(
        [Parameter(Mandatory,ParameterSetName='Replay')][AllowEmptyString()][string]$StatusJson,
        [Parameter(Mandatory,ParameterSetName='Query')][hashtable]$Boundary
    )
    if($PSCmdlet.ParameterSetName -ceq 'Query'){
        return ConvertTo-GcuReadOnlyReport -State (Invoke-GcuOffsetProbeCore -Boundary $Boundary -CpuPl)
    }
    $stream=$null
    try{
        $body=[byte[]]((ConvertTo-GcuMqttString 'Fan/Status')+[Text.UTF8Encoding]::new($false,$true).GetBytes($StatusJson))
        $stream=[IO.MemoryStream]::new([byte[]](New-GcuMqttPacket 0x30 $body),$false)
        $state=Read-GcuMqttFrame $stream ([Diagnostics.Stopwatch]::StartNew())
        return ConvertTo-GcuReadOnlyReport -State $state -Replay
    }catch{
        # 回放正文也可能含认证字段，只输出固定错误码。
        return ConvertTo-GcuReadOnlyReport -State ([pscustomobject]@{code='invalid_status'}) -Replay
    }finally{if($null -ne $stream){$stream.Dispose()}}
}
