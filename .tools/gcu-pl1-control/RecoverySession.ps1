#Requires -Version 7.5
. (Join-Path $PSScriptRoot 'PersistentMqtt.ps1')
. (Join-Path $PSScriptRoot 'ProfileSnapshot.ps1')
. (Join-Path $PSScriptRoot 'OfflineFlow.ps1')
. (Join-Path $PSScriptRoot 'RecoveryEvidence.ps1')

function Test-GcuRecoveryStates($Source,[object[]]$States,[int]$Pl1) {
    foreach($state in $States) {
        foreach($property in $Source.baseline.before.PSObject.Properties) {
            if($Source.baseline.before -is [Collections.IDictionary]){break}
            $expected=if($property.Name -ceq 'CPU_PL1'){$Pl1}else{$property.Value}
            if(-not [object]::Equals($state.($property.Name),$expected)){return $false}
        }
        if($Source.baseline.before -is [Collections.IDictionary]) {
            foreach($name in $Source.baseline.before.Keys) {
                $expected=if($name -ceq 'CPU_PL1'){$Pl1}else{$Source.baseline.before[$name]}
                if(-not [object]::Equals($state.$name,$expected)){return $false}
            }
        }
    }
    return $true
}

function Get-GcuRecoveryClassification($Source,$Observation) {
    if(-not $Observation.valid -or $Observation.identityBefore -cne $Source.identity -or $Observation.identityAfter -cne $Source.identity){return 'conflict'}
    $pl1=$Observation.before.CPU_PL1
    if($pl1 -notin @($Source.appliedPl1,$Source.baselinePl1) -or -not (Test-GcuRecoveryStates $Source $Observation.observedStates $pl1)){return 'conflict'}
    $phase=if($pl1 -eq $Source.baselinePl1){'Restored'}else{'Applied'}
    $comparison=Compare-GcuProfileSnapshot -Baseline $Source.baseline.snapshot -Current $Observation.snapshot -Phase $phase -ApplyPl1 $Source.appliedPl1
    $Observation|Add-Member -NotePropertyName comparison -NotePropertyValue $comparison -Force
    if(-not $comparison.matched){return 'conflict'}
    if($pl1 -eq $Source.baselinePl1){return 'original'}
    return 'applied'
}

function Invoke-GcuRecoverySession {
    param([Parameter(Mandatory)]$Source,[Parameter(Mandatory)][Guid]$CheckId,[Parameter(Mandatory)][hashtable]$Transport,
        [Parameter(Mandatory)][string]$ClientId,[Parameter(Mandatory)][string]$Username,[Parameter(Mandatory)][string]$Password,
        [Parameter(Mandatory)][scriptblock]$ReadIdentity,[Parameter(Mandatory)][scriptblock]$ReadSnapshot,[Parameter(Mandatory)][scriptblock]$ReadFirmware,
        [Parameter(Mandatory)][ValidateSet('offline_simulation','field_diagnostic')][string]$InputKind)
    if('Gcu.VerifiedRecoverySource' -cnotin $Source.PSObject.TypeNames){throw 'Verified recovery source required.'}
    $check=New-GcuRecoveryCheck $CheckId $Source
    $result=[pscustomobject]@{
        inputKind=$InputKind;status='failed';recovery='unconfirmed';restoreAttempted=$false;cancelled=$false;closed=$false;evidenceComplete=$true
        hardwareVerified=$false;recoveryConfirmed=$false;FormalEligible=$false;ConcurrencyVerified=$false
        requestCorrelated=$false;serviceFreshnessConfirmed=$false;fullServiceMemoryRecovery='unconfirmed'
        observations=[ordered]@{};errors=[Collections.Generic.List[object]]::new()
    }
    $context=@{session=$null;stage='Initialize';recordFailed=$false}
    function Save-Stage($Stage,$Value) {
        try {Write-GcuRecoveryEvidence $check $Stage $Value;return $true}
        catch {$result.evidenceComplete=$false;$context.recordFailed=$true;$result.errors.Add((ConvertTo-GcuRecoveryError $_ $Stage 'evidence_write_failed'));return $false}
    }
    function Read-RecoveryObservation([string]$Stage) {
        $first=$null;$second=$null;$snapshot=$null;$firmware=$null;$identityBefore=$null;$identityAfter=$null
        $timings=[Collections.Generic.List[object]]::new()
        function Measure-RecoveryRead([string]$Kind,[scriptblock]$Action) {
            $context.stage=$Stage+':'+$Kind
            $timing=[pscustomobject]@{kind=$Kind;startedTick=[long](& $Transport.Clock);startedAtUtc=(& $Transport.Utc);completedTick=$null;completedAtUtc=$null}
            $timings.Add($timing)
            try {& $Action} finally {$timing.completedTick=[long](& $Transport.Clock);$timing.completedAtUtc=& $Transport.Utc}
        }
        try {
            $identityBefore=Measure-RecoveryRead 'identity_before' {& $ReadIdentity}
            if($identityBefore -cne $Source.identity){throw 'Source identity changed.'}
            $first=Measure-RecoveryRead 'query_before' {Invoke-GcuSessionOperation $context.session Query}
            $snapshot=Measure-RecoveryRead 'profile' {& $ReadSnapshot}
            $firmware=Measure-RecoveryRead 'firmware' {& $ReadFirmware}
            $second=Measure-RecoveryRead 'query_after' {Invoke-GcuSessionOperation $context.session Query}
            $identityAfter=Measure-RecoveryRead 'identity_after' {& $ReadIdentity}
        } catch {
            $result.errors.Add((ConvertTo-GcuRecoveryError $_ $context.stage 'observation_failed'))
            if($null -ne $context.session.lastError){$result.errors.Add($context.session.lastError)}
        }
        $unknown=[pscustomobject]@{service=@{code='invalid_status';operatingMode=$null;fields=@{}}}
        $before=if($null -ne $first.candidate){$first.candidate}else{$unknown}
        $after=if($null -ne $second.candidate){$second.candidate}else{$unknown}
        $windows=@($first,$second | Where-Object {$null -ne $_})
        if($context.session.faulted -and $context.session.pendingStatus.Count){$windows+=@([pscustomobject]@{status='unconfirmed';observedReports=@($context.session.pendingStatus | ForEach-Object report)})}
        $identity=if($identityAfter){$identityAfter}elseif($identityBefore){$identityBefore}else{'unconfirmed'}
        $values=@(if($null -ne $firmware){$firmware.values})
        $firmwareClosed=if($firmware.closed -is [bool]){$firmware.closed}else{$null}
        $observation=ConvertTo-GcuObservation -Before $before -After $after -Snapshot $snapshot -Firmware $values -FirmwareClosed ($firmwareClosed -eq $true) -Identity $identity -StatusWindows $windows
        $observation|Add-Member firmwareClosed $firmwareClosed
        $observation|Add-Member identityBefore $identityBefore
        $observation|Add-Member identityAfter $identityAfter
        $observation|Add-Member timings $timings.ToArray()
        if($identityBefore -cne $Source.identity -or $identityAfter -cne $Source.identity){$observation.valid=$false}
        $result.observations[$Stage]=$observation
        return $observation
    }
    try {
        if(Test-GcuRecoveryCancellation $check){$result.cancelled=$true;throw 'Cancelled before connection.'}
        try {$context.session=Open-GcuRecoverySession -Transport $Transport -ClientId $ClientId -Username $Username -Password $Password -Source $Source}
        catch {$context.session=$_.Exception.Data['GcuSession'];throw}
        $currentObservation=Read-RecoveryObservation 'Current'
        $classification=Get-GcuRecoveryClassification $Source $currentObservation
        if(-not (Save-Stage 'Current' $currentObservation)){throw 'Current evidence was not saved.'}
        $result.cancelled=Test-GcuRecoveryCancellation $check
        if($result.cancelled){throw 'Cancelled before restoration.'}
        if($classification -ceq 'conflict'){$result.status='conflict';throw 'Current observation conflicts with source.'}
        if($classification -ceq 'original'){$result.recovery='observed_original_without_restore'}
        else {
            $context.stage='BeforeRestoreRequest'
            if((& $ReadIdentity) -cne $Source.identity){$result.status='conflict';throw 'Source identity changed.'}
            $current=[pscustomobject]@{PSTypeName='Gcu.RecoveryCurrent';source=$Source;classification='applied';observation=$currentObservation}
            $beforeSend={param($frames)
                $identity=& $ReadIdentity
                $result.cancelled=Test-GcuRecoveryCancellation $check
                $states=[Collections.Generic.List[object]]::new()
                $matched=$identity -ceq $Source.identity -and -not $result.cancelled
                foreach($frame in $frames) {
                    $normalized=ConvertTo-GcuObservation -Before $frame.report -After $frame.report -Snapshot $currentObservation.snapshot -Firmware $currentObservation.firmware -FirmwareClosed $true -Identity $identity
                    foreach($state in $normalized.observedStates){$states.Add($state)}
                    if(-not $frame.complete -or -not $normalized.valid -or -not (Test-GcuRecoveryStates $Source $normalized.observedStates $Source.appliedPl1)){$matched=$false}
                }
                if(-not (Save-Stage 'BeforeRestoreRequest' @{PL1=[string]$Source.baselinePl1;identity=$identity;matched=$matched;cancelled=$result.cancelled;observedStates=$states.ToArray()})){$matched=$false}
                if(-not $matched -and -not $result.cancelled){$result.status='conflict'}
                return $matched
            }
            $null=Invoke-GcuIndependentRestore -Session $context.session -Current $current -BeforeSend $beforeSend
            $result.restoreAttempted=$context.session.restoreAttempted
            $restored=Read-RecoveryObservation 'Restored'
            $restoredClass=Get-GcuRecoveryClassification $Source $restored
            $null=Save-Stage 'Restored' $restored
            if($restoredClass -ceq 'original'){$result.recovery='observed_original'}
        }
        if($result.recovery -cin @('observed_original','observed_original_without_restore') -and $result.evidenceComplete) {
            $result.status=if($InputKind -ceq 'offline_simulation'){'simulated_completed'}else{'diagnostic_completed'}
        }
    } catch {
        $result.errors.Add((ConvertTo-GcuRecoveryError $_ $context.stage 'recovery_stopped'))
        if($null -ne $context.session.lastError){$result.errors.Add($context.session.lastError)}
    } finally {
        if($null -ne $context.session) {
            $result.restoreAttempted=$context.session.restoreAttempted
            try {Close-GcuPersistentSession $context.session}
            catch {
                $result.errors.Add((ConvertTo-GcuRecoveryError $_ 'Close' 'close_failed'))
                if($null -ne $context.session.lastError -and -not $result.errors.Contains($context.session.lastError)){$result.errors.Add($context.session.lastError)}
                $result.recovery='unconfirmed';$result.status='failed'
            }
            finally {$result.closed=$context.session.closed}
            $null=Save-Stage 'Protocol' $context.session.trace.ToArray()
        } else {$result.closed=$true}
        try {$result.cancelled=Test-GcuRecoveryCancellation $check}
        catch {$result.errors.Add((ConvertTo-GcuRecoveryError $_ 'Cancellation' 'cancel_check_failed'));$result.status='failed'}
        if($result.cancelled -and -not $result.restoreAttempted){$result.status='cancelled'}
        if(-not $result.evidenceComplete){$result.status='failed'}
        if(-not (Save-Stage 'Finished' $result)){$result.status='failed'}
        try {Write-GcuRecoveryEvidence $check Finished $result -Completion}
        catch {$result.evidenceComplete=$false;$result.status='failed';$result.errors.Add((ConvertTo-GcuRecoveryError $_ 'Completion' 'evidence_write_failed'))}
    }
    [pscustomobject]@{checkId=$check.checkId;sourceRunId=$check.sourceRunId;path=$check.path;result=$result}
}
