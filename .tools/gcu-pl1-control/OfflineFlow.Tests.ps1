. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'ProfileSnapshot.ps1')
$implementation=Join-Path $PSScriptRoot 'OfflineFlow.ps1'
if(Test-Path -LiteralPath $implementation){. $implementation}
function Report([int]$Pl1=80){
    return [pscustomobject]@{inputKind='offline_replay';service=@{code='replayed_status';operatingMode=1;fields=@{
        OfficeProfileIndex=0;GamingProfileIndex=0;TurboProfileIndex=0;ProfileName='Mode1_Profile1'
        CPU_PL1=$Pl1;CPU_PL1Minimum=10;CPU_PL1Maximum=80;CPU_PL2=80;CPU_PL2Minimum=10;CPU_PL2Maximum=80
        CPU_PL4=165;CPU_PL4Minimum=10;CPU_PL4Maximum=165;CPU_AmdSPL=55;CPU_AmdSPPT=55
    }}}
}
function Observation([int]$Pl1=80){
    ConvertTo-GcuObservation -Before (Report $Pl1) -After (Report $Pl1) -Snapshot (Snapshot $Pl1) -Firmware @($Pl1,80,165) -FirmwareClosed $true -Identity 'synthetic-service-instance'
}
function Run-Flow([hashtable]$Options=@{}){
    $script:flowOptions=$Options
    $script:actions=[Collections.Generic.List[object]]::new();$script:waits=[Collections.Generic.List[int]]::new();$script:closed=0
    $boundary=@{
        Observe={param($stage)
            if($script:flowOptions.throwRead -ceq $stage){throw 'simulated read failure'}
            if($script:flowOptions.ContainsKey($stage)){return & $script:flowOptions[$stage]}
            $watts=if($stage -in @('Applied','BeforeRestore')){75}else{80}
            return Observation $watts
        }
        Send={param($request)
            $script:actions.Add($request)
            if($script:flowOptions.throwSend -eq $request.PL1){throw 'simulated send uncertainty'}
        }
        Wait={param($seconds)$script:waits.Add($seconds);if($script:flowOptions.waitFailure){throw 'simulated wait failure'};if($script:flowOptions.waitObservation){& $script:flowOptions.waitObservation}}
        Cancelled={param($stage) return ($script:flowOptions.cancel -ceq $stage)}
        Record={param($stage,$value)if($script:flowOptions.recordFailure -ceq $stage){throw 'simulated evidence failure'}}
        Close={$script:closed++;if($script:flowOptions.closeFailure){throw 'simulated close failure'}}
    }
    Invoke-GcuOfflineFlow -Boundary $boundary
}
Check 'observation binds cache profile and independent firmware without inventing freshness' {
    $o=Observation
    Assert $o.valid;Assert (-not $o.requestCorrelated);Assert (-not $o.serviceFreshnessConfirmed)
}
Check 'observation accepts serialized report data without losing field types' {
    $report=Report|ConvertTo-Json -Depth 6|ConvertFrom-Json
    Assert (ConvertTo-GcuObservation $report $report (Snapshot) @(80,80,165) $true 'same').valid
}
Check 'extended readonly replay feeds observation without invented fields' {
    $readRoot=Join-Path $PSScriptRoot '../gcu-readonly-state'
    . (Join-Path $readRoot 'MqttStatus.ps1');. (Join-Path $readRoot 'OffsetProbe.ps1');. (Join-Path $readRoot 'ReadOnlyState.ps1')
    $raw=[ordered]@{OperatingMode='1'}
    foreach($key in (Report).service.fields.Keys){$raw[$key]=[string](Report).service.fields[$key]}
    $parsed=Get-GcuReadOnlyState -StatusJson ($raw|ConvertTo-Json -Compress)
    Assert (ConvertTo-GcuObservation $parsed $parsed (Snapshot) @(80,80,165) $true 'same').valid
}
Check 'observation rejects missing fields and firmware close failure' {
    $r=Report;$r.service.fields.Remove('CPU_AmdSPL')
    Assert (-not (ConvertTo-GcuObservation $r (Report) (Snapshot) @(80,80,165) $true 'same').valid)
    Assert (-not (ConvertTo-GcuObservation (Report) (Report) (Snapshot) @(80,80,165) $false 'same').valid)
}
Check 'mixed observations cannot confirm an application' {
    $o=ConvertTo-GcuObservation (Report 75) (Report 75) (Snapshot 75) @(80,80,165) $true 'same'
    Assert (-not $o.valid)
}
Check 'normal path sends exactly one PL1-only request each and waits 30 seconds' {
    $r=Run-Flow
    Assert ($r.status -ceq 'simulated_completed');Assert ($r.recovery -ceq 'observed_original')
    Assert ($script:actions.Count -eq 2);Assert ($script:actions[0].PL1 -ceq '75');Assert ($script:actions[1].PL1 -ceq '80')
    foreach($request in $script:actions){Assert ($request.Count -eq 2);Assert ($request.Action -ceq 'SET_OPERATING_MODE_DETAIL')}
    Assert ($script:waits.Count -eq 1 -and $script:waits[0] -eq 30);Assert ($script:closed -eq 1)
    Assert (-not $r.hardwareVerified -and -not $r.recoveryConfirmed -and -not $r.FormalEligible -and -not $r.ConcurrencyVerified)
}
Check 'bad baseline refuses both requests' {
    $r=Run-Flow @{Baseline={Observation 75}}
    Assert ($script:actions.Count -eq 0);Assert ($r.status -ceq 'rejected')
}
Check 'baseline window conflict prevents first setting even when candidates match' {
    $r=Run-Flow @{Baseline={
        $old=Report;$old.service.fields.GamingProfileIndex=1
        $window=[pscustomobject]@{status='candidate_received';observedReports=@($old)}
        ConvertTo-GcuObservation (Report) (Report) (Snapshot) @(80,80,165) $true 'synthetic-service-instance' -StatusWindows @($window)
    }}
    Assert ($script:actions.Count -eq 0);Assert ($r.status -ceq 'rejected')
}
Check 'cancellation before sending has no setting attempts' {
    $r=Run-Flow @{cancel='BeforeApply'}
    Assert ($script:actions.Count -eq 0);Assert ($r.status -ceq 'cancelled')
}
Check 'cancel after applying skips wait and still restores conditionally' {
    $r=Run-Flow @{cancel='AfterApply'}
    Assert ($script:waits.Count -eq 0);Assert ($script:actions.Count -eq 2);Assert ($r.status -ceq 'cancelled')
}
Check 'cancel while waiting does not bypass restore' {
    $r=Run-Flow @{cancel='AfterWait'}
    Assert ($script:actions.Count -eq 2);Assert ($r.status -ceq 'cancelled')
}
Check 'AMD cache change is a conflict even before disk changes' {
    $r=Run-Flow @{BeforeRestore={
        $a=Report 75;$a.service.fields.CPU_AmdSPL=54
        ConvertTo-GcuObservation $a $a (Snapshot 75) @(75,80,165) $true 'synthetic-service-instance'
    }}
    Assert ($script:actions.Count -eq 1);Assert ($r.status -ceq 'conflict')
}
Check 'observed mode conflict stays latched after values return' {
    $r=Run-Flow @{Applied={
        $a=Report 75;$a.service.operatingMode=0
        ConvertTo-GcuObservation $a $a (Snapshot 75) @(75,80,165) $true 'synthetic-service-instance'
    }}
    Assert ($script:actions.Count -eq 1);Assert ($r.status -ceq 'conflict')
}
Check 'wait-period conflict is latched even if it returns to original before restore' {
    $r=Run-Flow @{waitObservation={
        $a=Report 75;$a.service.fields.GamingProfileIndex=1
        ConvertTo-GcuObservation $a $a (Snapshot 75) @(75,80,165) $true 'synthetic-service-instance'
    }}
    Assert ($script:actions.Count -eq 1);Assert ($r.status -ceq 'conflict')
}
Check 'service-only wait evidence does not claim new firmware or archive reads' {
    $r=Run-Flow @{waitObservation={
        $o=Observation 75
        [pscustomobject]@{valid=$true;serviceOnly=$true;observedStates=$o.observedStates;identity=$o.identity;firmware=@();snapshot=$null}
    }}
    Assert ($r.status -ceq 'simulated_completed');Assert ($null -eq $r.observations.Wait0.snapshot)
}
Check 'service-only external setting change blocks restoration' {
    $r=Run-Flow @{waitObservation={
        $o=Observation 75;$o.before.GamingProfileIndex=1
        [pscustomobject]@{valid=$true;serviceOnly=$true;observedStates=@($o.before);identity=$o.identity;firmware=@();snapshot=$null}
    }}
    Assert ($r.status -ceq 'conflict');Assert ($script:actions.Count -eq 1)
}
Check 'wait failure cannot erase a conflict already emitted' {
    $r=Run-Flow @{waitObservation={
        $a=Report 75;$a.service.fields.GamingProfileIndex=1
        ConvertTo-GcuObservation $a $a (Snapshot 75) @(75,80,165) $true 'synthetic-service-instance'
        throw 'simulated wait failure after observation'
    }}
    Assert ($script:actions.Count -eq 1);Assert ($r.status -ceq 'conflict')
    Assert ($r.observations.Contains('Wait0'))
}
Check 'invalid wait observation preserves failure while allowing conditional restoration' {
    foreach($kind in @('close','window')){
        $script:invalidWaitKind=$kind
        $r=Run-Flow @{waitObservation={
            if($script:invalidWaitKind -ceq 'close'){
                ConvertTo-GcuObservation (Report 75) (Report 75) (Snapshot 75) @(75,80,165) $false 'synthetic-service-instance'
            }else{
                $window=[pscustomobject]@{status='unconfirmed';observedReports=@()}
                ConvertTo-GcuObservation (Report 75) (Report 75) (Snapshot 75) @(75,80,165) $true 'synthetic-service-instance' -StatusWindows @($window)
            }
        }}
        Assert ($script:actions.Count -eq 2);Assert ($r.status -ceq 'failed');Assert ($r.errors.Count -gt 0)
        Assert ($r.recovery -ceq 'observed_original')
    }
}
Check 'queued non-PL1 conflict is not hidden by matching query candidates' {
    $r=Run-Flow @{BeforeRestore={
        $old=Report 75;$old.service.fields.CPU_AmdSPL=54
        $window=[pscustomobject]@{status='candidate_received';observedReports=@($old)}
        ConvertTo-GcuObservation (Report 75) (Report 75) (Snapshot 75) @(75,80,165) $true 'synthetic-service-instance' -StatusWindows @($window)
    }}
    Assert ($script:actions.Count -eq 1);Assert ($r.status -ceq 'conflict')
}
Check 'ambiguous selection cannot authorize restoration' {
    $r=Run-Flow @{BeforeRestore={
        $window=[pscustomobject]@{status='unconfirmed';observedReports=@()}
        ConvertTo-GcuObservation (Report 75) (Report 75) (Snapshot 75) @(75,80,165) $true 'synthetic-service-instance' -StatusWindows @($window)
    }}
    Assert ($script:actions.Count -eq 1);Assert ($r.recovery -ceq 'unconfirmed')
}
Check 'service identity change blocks restore' {
    $r=Run-Flow @{BeforeRestore={ConvertTo-GcuObservation (Report 75) (Report 75) (Snapshot 75) @(75,80,165) $true 'other-instance'}}
    Assert ($script:actions.Count -eq 1);Assert ($r.status -ceq 'conflict')
}
Check 'identity mismatch observed within a group stays a conflict' {
    $r=Run-Flow @{Applied={
        $o=Observation 75;$o.valid=$false
        $o|Add-Member -NotePropertyName identityBefore -NotePropertyValue 'other'
        $o|Add-Member -NotePropertyName identityAfter -NotePropertyValue 'synthetic-service-instance'
        $o
    }}
    Assert ($r.status -ceq 'conflict');Assert ($script:actions.Count -eq 1)
}
Check 'extra profile change blocks restore' {
    $r=Run-Flow @{BeforeRestore={
        $s=ConvertFrom-GcuProfileBytes (Bytes ((Profile 75).Replace('"Offset":0','"Offset":2'))) (Bytes 'mode-baseline')
        ConvertTo-GcuObservation (Report 75) (Report 75) $s @(75,80,165) $true 'synthetic-service-instance'
    }}
    Assert ($script:actions.Count -eq 1);Assert ($r.status -ceq 'conflict')
}
Check 'late 75 after failed application can restore but cannot turn whole run successful' {
    $r=Run-Flow @{Applied={ConvertTo-GcuObservation (Report 75) (Report 75) (Snapshot 75) @(80,80,165) $true 'synthetic-service-instance'}}
    Assert ($script:actions.Count -eq 2);Assert ($r.status -ceq 'failed');Assert ($r.recovery -ceq 'observed_original')
}
Check 'uncertain send never retries 75 and still checks for conditional restore' {
    $r=Run-Flow @{throwSend='75'}
    Assert ($script:actions.Count -eq 2);Assert ($r.status -ceq 'failed')
}
Check 'already original before restore avoids another setting' {
    $r=Run-Flow @{BeforeRestore={Observation}}
    Assert ($script:actions.Count -eq 1);Assert ($r.recovery -ceq 'observed_original_without_restore')
    Assert ($r.status -cne 'simulated_completed')
}
Check 'read failure before restore never blindly sends 80' {
    $r=Run-Flow @{throwRead='BeforeRestore'}
    Assert ($script:actions.Count -eq 1);Assert ($r.recovery -ceq 'unconfirmed')
}
Check 'evidence failure before setting refuses writing' {
    $r=Run-Flow @{recordFailure='BeforeApply'}
    Assert ($script:actions.Count -eq 0);Assert (-not $r.evidenceComplete)
}
Check 'evidence failure after setting does not skip conditional cleanup' {
    $r=Run-Flow @{recordFailure='Applied'}
    Assert ($script:actions.Count -eq 2);Assert (-not $r.evidenceComplete);Assert ($r.status -ceq 'failed')
}
Check 'restoration and close failures never produce success' {
    foreach($options in @(@{throwSend='80'},@{closeFailure=$true},@{waitFailure=$true})){
        $r=Run-Flow $options
        Assert ($r.status -ceq 'failed');Assert ($script:actions.Count -le 2);Assert ($script:closed -eq 1)
    }
}
Check 'restored PL with other disk differences is not restoration' {
    $r=Run-Flow @{Restored={
        $s=ConvertFrom-GcuProfileBytes (Bytes ((Profile).Replace('"Offset":0','"Offset":2'))) (Bytes 'mode-baseline')
        ConvertTo-GcuObservation (Report) (Report) $s @(80,80,165) $true 'synthetic-service-instance'
    }}
    Assert ($r.status -ceq 'conflict');Assert ($r.recovery -ceq 'unconfirmed')
}
Finish-Tests
