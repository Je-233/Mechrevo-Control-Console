#Requires -Version 7.5
. (Join-Path $PSScriptRoot 'PersistentMqtt.ps1')
. (Join-Path $PSScriptRoot 'ProfileSnapshot.ps1')
. (Join-Path $PSScriptRoot 'OfflineFlow.ps1')
. (Join-Path $PSScriptRoot 'RunEvidence.ps1')

function ConvertTo-GcuServiceObservation($Frame,$Previous){
    $normalized=ConvertTo-GcuObservation -Before $Frame.report -After $Frame.report -Snapshot $Previous.snapshot -Firmware $Previous.firmware -FirmwareClosed $true -Identity $Previous.identity
    return [pscustomobject]@{
        valid=($Frame.complete -and $Frame.report.service.code -ceq 'replayed_status' -and $Frame.report.service.fieldsComplete -and $Frame.report.service.controlFieldsComplete)
        serviceOnly=$true;observedStates=$normalized.observedStates;identity=$Previous.identity;firmware=@();snapshot=$null
        receivedStartTick=$Frame.startedTick;receivedEndTick=$Frame.completedTick;retained=$Frame.retained
        requestCorrelated=$false;serviceFreshnessConfirmed=$false
    }
}

function Invoke-GcuSessionRun {
    param([Parameter(Mandatory)][hashtable]$Transport,[Parameter(Mandatory)][Guid]$RunId,
        [Parameter(Mandatory)][string]$ClientId,[Parameter(Mandatory)][string]$Username,[Parameter(Mandatory)][string]$Password,
        [Parameter(Mandatory)][scriptblock]$ReadIdentity,[Parameter(Mandatory)][scriptblock]$ReadSnapshot,[Parameter(Mandatory)][scriptblock]$ReadFirmware,
        [Parameter(Mandatory)][ValidateSet('offline_simulation','field_diagnostic')][string]$InputKind,
        [scriptblock]$CpuWork,[ValidateSet(60,75)][int]$ApplyPl1=75)
    $run=New-GcuEvidenceRun -RunId $RunId
    $context=@{session=$null;lastObservation=$null}
    $boundary=@{
        Observe={param($stage)
            if($null -eq $context.session){
                try {$context.session=Open-GcuPersistentSession -Transport $Transport -ClientId $ClientId -Username $Username -Password $Password -ApplyPl1 $ApplyPl1}
                catch {$context.session=$_.Exception.Data['GcuSession'];throw 'Session initialization failed.'}
            }
            $timings=[Collections.Generic.List[object]]::new()
            function Measure-Observation([string]$Kind,[scriptblock]$Action){
                $timing=[pscustomobject]@{kind=$Kind;startedTick=[long](& $Transport.Clock);startedAtUtc=(& $Transport.Utc);completedTick=$null;completedAtUtc=$null}
                $timings.Add($timing)
                try {& $Action}finally{$timing.completedTick=[long](& $Transport.Clock);$timing.completedAtUtc=& $Transport.Utc}
            }
            $unknown=[pscustomobject]@{service=@{code='invalid_status';operatingMode=$null;fields=@{}}}
            $first=$null;$second=$null;$snapshot=$null;$firmware=$null;$identityBefore=$null;$identityAfter=$null
            try {
                $identityBefore=& $ReadIdentity
                $first=Measure-Observation 'query_before' {Invoke-GcuSessionOperation $context.session Query}
                $snapshot=Measure-Observation 'profile' {& $ReadSnapshot}
                $firmware=Measure-Observation 'firmware' {& $ReadFirmware}
                $second=Measure-Observation 'query_after' {Invoke-GcuSessionOperation $context.session Query}
                $identityAfter=& $ReadIdentity
            } catch {}
            $before=if($null -ne $first.candidate){$first.candidate}else{$unknown}
            $after=if($null -ne $second.candidate){$second.candidate}else{$unknown}
            $windows=@($first,$second|Where-Object {$null -ne $_})
            if($context.session.faulted -and $context.session.pendingStatus.Count){
                $windows+=@([pscustomobject]@{status='unconfirmed';observedReports=@($context.session.pendingStatus|ForEach-Object {$_.report})})
            }
            [object[]]$values=@();if($null -ne $firmware){$values=@($firmware.values)}
            $identity=if($null -ne $identityAfter){$identityAfter}elseif($null -ne $identityBefore){$identityBefore}else{'identity_unconfirmed'}
            $observation=ConvertTo-GcuObservation -Before $before -After $after -Snapshot $snapshot -Firmware $values -FirmwareClosed ($null -ne $firmware -and $firmware.closed) -Identity $identity -StatusWindows $windows
            if($identityBefore -cne $identityAfter){$observation.valid=$false}
            $observation|Add-Member -NotePropertyName identityBefore -NotePropertyValue $identityBefore
            $observation|Add-Member -NotePropertyName identityAfter -NotePropertyValue $identityAfter
            $observation|Add-Member -NotePropertyName timings -NotePropertyValue $timings.ToArray()
            $context.lastObservation=$observation
            return $observation
        }
        Send={param($request,$approve)
            $operation=if($request.PL1 -ceq [string]$ApplyPl1){'Apply'}elseif($request.PL1 -ceq '80'){'Restore'}else{throw 'Unsupported fixed request.'}
            $exchange=Invoke-GcuSessionOperation $context.session $operation -BeforeSend {
                param($frames)
                $observations=@(foreach($frame in $frames){ConvertTo-GcuServiceObservation $frame $context.lastObservation})
                & $approve $operation $observations (& $ReadIdentity)
            }
            return -not ($exchange -is [bool] -and -not $exchange)
        }
        Wait={param($seconds)
            Receive-GcuSessionWait $context.session $seconds {Test-GcuRunCancellation -Run $run} | ForEach-Object {
                ConvertTo-GcuServiceObservation $_ $context.lastObservation
            }
        }
        Cancelled={param($stage)Test-GcuRunCancellation -Run $run}
        Record={param($stage,$value)
            if($stage -ceq 'Finished'){$value|Add-Member -NotePropertyName sessionError -NotePropertyValue $context.session.lastError}
            Write-GcuRunEvidence -Run $run -Stage $stage -Value $value|Out-Null
        }
        Close={if($null -ne $context.session){Close-GcuPersistentSession $context.session}}
        Protocol={if($null -ne $context.session){return ,$context.session.trace.ToArray()};return ,@()}
    }
    if($null -ne $CpuWork){
        $boundary.Work={param($accept)& $CpuWork $context.session $run $accept $context.lastObservation}
    }
    $result=Invoke-GcuOfflineFlow -Boundary $boundary -InputKind $InputKind -ApplyPl1 $ApplyPl1
    try {Complete-GcuEvidenceRun -Run $run -Result $result|Out-Null}
    catch {$result.status='failed';$result.evidenceComplete=$false;$result.errors.Add('completion:write_failed')}
    return [pscustomobject]@{runId=$RunId.ToString('D');path=$run.path;result=$result}
}

function Invoke-GcuSessionSimulation {
    param([Parameter(Mandatory)][hashtable]$Transport,[Parameter(Mandatory)][Guid]$RunId,
        [Parameter(Mandatory)][string]$ClientId,[Parameter(Mandatory)][string]$Username,[Parameter(Mandatory)][string]$Password,
        [Parameter(Mandatory)][scriptblock]$ReadIdentity,[Parameter(Mandatory)][scriptblock]$ReadSnapshot,[Parameter(Mandatory)][scriptblock]$ReadFirmware)
    Invoke-GcuSessionRun @PSBoundParameters -InputKind offline_simulation
}
