function ConvertTo-GcuObservation {
    param([Parameter(Mandatory)]$Before,[Parameter(Mandatory)]$After,[Parameter(Mandatory)][AllowNull()]$Snapshot,
        [Parameter(Mandatory)][AllowEmptyCollection()][object[]]$Firmware,[Parameter(Mandatory)][bool]$FirmwareClosed,[Parameter(Mandatory)][string]$Identity,
        [object[]]$StatusWindows=@())
    $integerNames=@('OfficeProfileIndex','GamingProfileIndex','TurboProfileIndex','CPU_PL1','CPU_PL1Minimum','CPU_PL1Maximum',
        'CPU_PL2','CPU_PL2Minimum','CPU_PL2Maximum','CPU_PL4','CPU_PL4Minimum','CPU_PL4Maximum','CPU_AmdSPL','CPU_AmdSPPT')
    $states=[Collections.Generic.List[object]]::new();$valid=$FirmwareClosed -and -not [string]::IsNullOrWhiteSpace($Identity)
    $reports=[Collections.Generic.List[object]]::new();$reports.Add($Before);$reports.Add($After)
    foreach($window in $StatusWindows){
        if($window.status -cne 'candidate_received'){$valid=$false}
        foreach($report in $window.observedReports){$reports.Add($report)}
    }
    foreach($report in $reports){
        $state=[ordered]@{OperatingMode=$report.service.operatingMode;ProfileName=$report.service.fields.ProfileName}
        if($report.service.code -cnotin @('replayed_status','cached_status_received') -or ($state.OperatingMode -isnot [int] -and $state.OperatingMode -isnot [long]) -or $state.OperatingMode -notin @(0,1,2) -or $state.ProfileName -isnot [string] -or [string]::IsNullOrWhiteSpace($state.ProfileName)){$valid=$false}
        else {$state.OperatingMode=[int]$state.OperatingMode}
        foreach($name in $integerNames){
            $value=$report.service.fields.$name;$state[$name]=$value
            if($value -isnot [int] -and $value -isnot [long]){$valid=$false}
            elseif($value -lt [int]::MinValue -or $value -gt [int]::MaxValue){$valid=$false}
            else {$state[$name]=[int]$value}
        }
        $states.Add($state)
    }
    foreach($key in $states[0].Keys){if(-not [object]::Equals($states[0][$key],$states[1][$key])){$valid=$false}}
    for($index=2;$index -lt $states.Count;$index++){
        foreach($key in $states[0].Keys){if($key -cne 'CPU_PL1' -and -not [object]::Equals($states[0][$key],$states[$index][$key])){$valid=$false}}
    }
    if($Firmware.Count -ne 3){$valid=$false}
    foreach($value in $Firmware){if(($value -isnot [int] -and $value -isnot [long]) -or $value -lt 0 -or $value -gt 255){$valid=$false}}
    if($valid){
        $fields=$states[0]
        foreach($name in @('OfficeProfileIndex','GamingProfileIndex','TurboProfileIndex')){if($fields[$name] -notin @(0,1,2,3,4)){$valid=$false}}
        $index=0
        foreach($name in @('CPU_PL1','CPU_PL2','CPU_PL4')){
            if($fields[$name+'Minimum'] -gt $fields[$name+'Maximum'] -or $fields[$name] -lt $fields[$name+'Minimum'] -or $fields[$name] -gt $fields[$name+'Maximum'] -or $fields[$name] -ne $Firmware[$index]){$valid=$false}
            $index++
        }
        if($fields.ProfileName -cne $Snapshot.name -or $fields.CPU_PL1 -ne $Snapshot.pl1 -or $fields.CPU_PL2 -ne $Snapshot.pl2 -or $fields.CPU_PL4 -ne $Snapshot.pl4 -or $fields.CPU_AmdSPL -ne $Snapshot.amdSpl -or $fields.CPU_AmdSPPT -ne $Snapshot.amdSppt -or $fields.CPU_AmdSPL -gt $fields.CPU_AmdSPPT){$valid=$false}
    }
    return [pscustomobject]@{
        valid=$valid;before=$states[0];after=$states[1];observedStates=$states.ToArray();snapshot=$Snapshot;firmware=$Firmware.Clone();identity=$Identity
        requestCorrelated=$false;serviceFreshnessConfirmed=$false
    }
}

function Invoke-GcuOfflineFlow {
    param([Parameter(Mandatory)][hashtable]$Boundary,[ValidateSet('offline_simulation','field_diagnostic')][string]$InputKind='offline_simulation',[ValidateSet(60,75)][int]$ApplyPl1=75)
    foreach($name in @('Observe','Send','Wait','Cancelled','Record','Close')){
        if($Boundary[$name] -isnot [scriptblock]){throw 'Missing offline boundary callback.'}
    }
    if($Boundary.ContainsKey('Work') -and $Boundary.Work -isnot [scriptblock]){throw 'Invalid work boundary.'}
    if($ApplyPl1 -eq 60 -and -not $Boundary.ContainsKey('Work')){throw 'Gaming60 requires the monster work boundary.'}
    $result=[pscustomobject]@{
        inputKind=$InputKind;status='rejected';recovery='not_attempted';applyAttempted=$false;restoreAttempted=$false
        evidenceComplete=$true;closed=$false;errors=[Collections.Generic.List[string]]::new();observations=[ordered]@{}
        hardwareVerified=$false;recoveryConfirmed=$false;FormalEligible=$false;ConcurrencyVerified=$false
        requestCorrelated=$false;serviceFreshnessConfirmed=$false;fullServiceMemoryRecovery='unconfirmed'
    }
    $flow=@{failed=$false;conflict=$false;cancelled=$false;baseline=$null;workSettled=$true;workIndex=0}
    function Record-Stage([string]$Stage,$Value){
        try {& $Boundary.Record $Stage $Value|Out-Null;return $true}
        catch {$result.evidenceComplete=$false;$flow.failed=$true;$result.errors.Add('record:'+ $Stage);return $false}
    }
    function Accept-Observation([string]$Stage,$observation){
        $result.observations[$Stage]=$observation
        $null=Record-Stage $Stage $observation
        if($Stage -cne 'Baseline' -and ($null -eq $observation -or -not $observation.valid)){$flow.failed=$true;$result.errors.Add('invalid:'+ $Stage)}
        if($null -ne $flow.baseline -and $null -ne $observation){
            $base=$flow.baseline
            if($base.identity -cne $observation.identity){$flow.conflict=$true}
            foreach($name in @('identityBefore','identityAfter')){if($null -ne $observation.$name -and $base.identity -cne $observation.$name){$flow.conflict=$true}}
            foreach($state in $observation.observedStates){
                foreach($key in $base.before.Keys){
                    if($key -cne 'CPU_PL1' -and $null -ne $state[$key] -and -not [object]::Equals($base.before[$key],$state[$key])){$flow.conflict=$true}
                }
            }
            if(-not $observation.serviceOnly -and $null -ne $observation.snapshot){
                foreach($index in @(1,2)){if($observation.firmware.Count -gt $index -and $base.firmware[$index] -ne $observation.firmware[$index]){$flow.conflict=$true}}
                $difference=Compare-GcuProfileSnapshot $base.snapshot $observation.snapshot Applied -ApplyPl1 $ApplyPl1
                if(@($difference.differences|Where-Object {$_ -cne '/CPU/PL1'}).Count){$flow.conflict=$true}
            }
        }
        return $observation
    }
    function Observe-Stage([string]$Stage){
        try {$observation=& $Boundary.Observe $Stage}
        catch {$flow.failed=$true;$result.errors.Add('observe:'+ $Stage);return $null}
        return Accept-Observation $Stage $observation
    }
    function Is-Stage($Observation,[string]$Phase){
        if($null -eq $Observation -or -not $Observation.valid){return $false}
        $expected=if($Phase -ceq 'Applied'){$ApplyPl1}else{80}
        return ($Observation.before.CPU_PL1 -eq $expected -and (Compare-GcuProfileSnapshot $flow.baseline.snapshot $Observation.snapshot $Phase -ApplyPl1 $ApplyPl1).matched)
    }
    function Check-Cancel([string]$Stage){
        if(& $Boundary.Cancelled $Stage){$flow.cancelled=$true}
    }
    $beforeSend={
        param($operation,$observations,$identity)
        $valid=$true;$index=0
        if($identity -cne $flow.baseline.identity){
            $null=Accept-Observation ($operation+'Identity') ([pscustomobject]@{valid=$true;serviceOnly=$true;identity=$identity;observedStates=@()})
        }
        foreach($observation in $observations){
            $null=Accept-Observation ($operation+'Pending'+$index) $observation;$index++
            if(-not $observation.valid){$valid=$false}
            $expected=if($operation -eq 'Apply'){80}else{$ApplyPl1}
            foreach($state in $observation.observedStates){
                if($null -ne $state.CPU_PL1 -and $state.CPU_PL1 -ne $expected){$flow.conflict=$true}
            }
        }
        if($operation -eq 'Apply'){Check-Cancel 'BeforeApplySend'}
        return ($valid -and -not $flow.conflict -and ($operation -eq 'Restore' -or ($result.evidenceComplete -and -not $flow.cancelled)))
    }
    try {
        $baseline=Observe-Stage 'Baseline';$flow.baseline=$baseline
        $ready=$null -ne $baseline -and $baseline.valid -and $baseline.before.OperatingMode -eq 1 -and $baseline.before.GamingProfileIndex -eq 0 -and $baseline.before.CPU_PL1Minimum -le $ApplyPl1 -and $baseline.before.CPU_PL1Maximum -ge 80
        if($ready){$ready=(Compare-GcuProfileSnapshot $baseline.snapshot $baseline.snapshot Restored).matched}
        if($ready -and -not $flow.failed){
            Check-Cancel 'BeforeApply'
            if(-not $flow.cancelled -and (Record-Stage 'BeforeApply' @{PL1=[string]$ApplyPl1})){
                $result.applyAttempted=$true
                try {
                    $sent=& $Boundary.Send @{Action='SET_OPERATING_MODE_DETAIL';PL1=[string]$ApplyPl1} $beforeSend
                    if($sent -is [bool] -and -not $sent){$result.applyAttempted=$false;return $result}
                }
                catch {$flow.failed=$true;$result.errors.Add('send:'+$ApplyPl1)}
                $applied=Observe-Stage 'Applied'
                if(-not (Is-Stage $applied Applied)){$flow.failed=$true}
                Check-Cancel 'AfterApply'
                if(-not $flow.failed -and -not $flow.conflict -and -not $flow.cancelled){
                    if($Boundary.ContainsKey('Work')){
                        $flow.workSettled=$false
                        $work=& $Boundary.Work {
                            param($observation)
                            $null=Accept-Observation ('Wait'+$flow.workIndex) $observation;$flow.workIndex++
                            foreach($state in $observation.observedStates){
                                if($null -ne $state.CPU_PL1 -and $state.CPU_PL1 -ne $ApplyPl1){$flow.failed=$true;$result.errors.Add('work:pl1_changed')}
                            }
                            Check-Cancel 'DuringWork'
                            return (-not $flow.failed -and -not $flow.conflict -and -not $flow.cancelled)
                        }
                        if($null -eq $work){throw 'Work returned no settlement.'}
                        foreach($name in @('started','settled','cleanupConfirmed','measurementCompleted','cancelled')){
                            if($work.$name -isnot [bool]){throw 'Invalid work settlement.'}
                        }
                        $flow.workSettled=$work.settled -and (-not $work.started -or $work.cleanupConfirmed)
                        $result|Add-Member -NotePropertyName work -NotePropertyValue $work
                        if(-not $flow.workSettled){$flow.failed=$true;$result.errors.Add('work:cleanup_unconfirmed')}
                        if($work.cancelled){$flow.cancelled=$true}
                        if(-not $work.measurementCompleted -and -not $work.cancelled){$flow.failed=$true;$result.errors.Add('work:incomplete')}
                        foreach($errorCode in $work.errors){$flow.failed=$true;$result.errors.Add([string]$errorCode)}
                        Check-Cancel 'AfterWork'
                    }else{
                        $index=0
                        & $Boundary.Wait 30 | ForEach-Object {$null=Accept-Observation ('Wait'+$index) $_;$index++}
                        Check-Cancel 'AfterWait'
                    }
                }
            }
        }
    } catch {$flow.failed=$true;$result.errors.Add('flow:interrupted')}
    finally {
        try {
            if($result.applyAttempted -and -not $flow.workSettled){$result.recovery='unconfirmed';$flow.failed=$true}
            if($result.applyAttempted -and $flow.workSettled){
                $result.recovery='unconfirmed'
                $beforeRestore=Observe-Stage 'BeforeRestore'
                if(-not $flow.conflict -and (Is-Stage $beforeRestore Restored)){
                    $result.recovery='observed_original_without_restore';$flow.failed=$true
                } elseif(-not $flow.conflict -and (Is-Stage $beforeRestore Applied)){
                    $null=Record-Stage 'BeforeRestoreRequest' @{PL1='80'}
                    $result.restoreAttempted=$true
                    try {
                        $sent=& $Boundary.Send @{Action='SET_OPERATING_MODE_DETAIL';PL1='80'} $beforeSend
                        if($sent -is [bool] -and -not $sent){$result.restoreAttempted=$false}
                    }
                    catch {$flow.failed=$true;$result.errors.Add('send:80')}
                    if($result.restoreAttempted){
                        $restored=Observe-Stage 'Restored'
                        if(-not $flow.conflict -and (Is-Stage $restored Restored)){$result.recovery='observed_original'}
                        else {$flow.failed=$true}
                    }
                } else {$flow.failed=$true}
            }
        } catch {$flow.failed=$true;$result.errors.Add('recovery:interrupted')}
        try {& $Boundary.Close|Out-Null;$result.closed=$true}
        catch {$flow.failed=$true;$result.errors.Add('close:failed')}
        if($Boundary.ContainsKey('Protocol')){
            try {$protocol=& $Boundary.Protocol;$null=Record-Stage 'Protocol' $protocol}
            catch {$result.evidenceComplete=$false;$flow.failed=$true;$result.errors.Add('record:Protocol')}
        }
        $result.status=if($flow.conflict){'conflict'}elseif($flow.failed){'failed'}elseif($flow.cancelled){'cancelled'}elseif($result.restoreAttempted -and $result.recovery -ceq 'observed_original'){if($InputKind -eq 'field_diagnostic'){'diagnostic_completed'}else{'simulated_completed'}}else{'rejected'}
        $null=Record-Stage 'Finished' $result
        if(-not $result.evidenceComplete -and $result.status -cne 'conflict'){$result.status='failed'}
    }
    return $result
}
