#Requires -Version 7.5
$script:GcuEvidenceWorkspace=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$script:GcuEvidenceResults=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot 'results'))

function Assert-GcuEvidencePath([string]$Path){
    $full=[IO.Path]::GetFullPath($Path)
    if(-not $full.StartsWith($script:GcuEvidenceWorkspace+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Evidence path must stay in this project.'}
    for($part=$full;$part;$part=[IO.Path]::GetDirectoryName($part)){
        try {$attributes=[IO.File]::GetAttributes($part)}
        catch [IO.FileNotFoundException] {continue}
        catch [IO.DirectoryNotFoundException] {continue}
        if($attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Evidence paths must not contain reparse points.'}
    }
}

function Assert-GcuEvidenceRun($Run){
    $expected=Join-Path $script:GcuEvidenceResults ([Guid]$Run.runId).ToString('N')
    if(-not [StringComparer]::OrdinalIgnoreCase.Equals($expected,$Run.path)){throw 'Run path does not match its identity.'}
    Assert-GcuEvidencePath $expected
    $marker=Join-Path $expected 'started.once';Assert-GcuEvidencePath $marker
    if(-not [IO.File]::Exists($marker)){throw 'Run has no start marker.'}
}

function Write-GcuEvidenceFile([string]$Path,[byte[]]$Bytes){
    Assert-GcuEvidencePath $Path
    $stream=[IO.File]::Open($Path,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::None)
    try {$stream.Write($Bytes,0,$Bytes.Length);$stream.Flush($true)}finally{$stream.Dispose()}
}

function Select-GcuEvidenceFields($Value,[string[]]$Names){
    if($Value -isnot [Collections.IDictionary] -and $Value -isnot [pscustomobject]){throw 'Evidence must use a known object structure.'}
    $output=[ordered]@{}
    foreach($name in $Names){
        $present=if($Value -is [Collections.IDictionary]){$Value.Contains($name)}else{$null -ne $Value.PSObject.Properties[$name]}
        if(-not $present){continue}
        $item=$Value.$name
        if($null -ne $item -and $item -isnot [string] -and $item -isnot [bool] -and $item -isnot [int] -and $item -isnot [long] -and $item -isnot [DateTimeOffset] -and $item -isnot [DateTime]){throw 'Evidence scalar has an unsupported type.'}
        $output[$name]=$item
    }
    return $output
}

function ConvertTo-GcuEvidenceProjection($Run,[string]$Kind,$Value,[string]$Prefix){
    if($null -eq $Value){return $null}
    switch($Kind){
        'State' {
            return Select-GcuEvidenceFields $Value @('OperatingMode','ProfileName','OfficeProfileIndex','GamingProfileIndex','TurboProfileIndex',
                'CPU_PL1','CPU_PL1Minimum','CPU_PL1Maximum','CPU_PL2','CPU_PL2Minimum','CPU_PL2Maximum','CPU_PL4','CPU_PL4Minimum','CPU_PL4Maximum','CPU_AmdSPL','CPU_AmdSPPT')
        }
        'Snapshot' {
            if($Value.profileBytes -isnot [byte[]] -or $Value.mainOptionBytes -isnot [byte[]]){throw 'Snapshot requires original bytes.'}
            foreach($part in @('profile','mainOption')){
                $actual=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($Value.($part+'Bytes')))
                if($actual -cne $Value.($part+'Sha256')){throw 'Snapshot digest does not match original bytes.'}
            }
            foreach($entry in $Run.snapshots){
                if([object]::ReferenceEquals($entry.source,$Value) -and $entry.value.profileSha256 -ceq $Value.profileSha256 -and $entry.value.mainOptionSha256 -ceq $Value.mainOptionSha256){return $entry.value}
            }
            $out=Select-GcuEvidenceFields $Value @('profileSha256','mainOptionSha256','name','activated','pl1','pl2','pl4','amdSpl','amdSppt')
            $number=$Run.snapshots.Count+1
            foreach($part in @('profile','mainOption')){
                $file=('{0}-{1:D4}-{2}.bin' -f $Prefix,$number,$part)
                Write-GcuEvidenceFile (Join-Path $Run.path $file) $Value.($part+'Bytes')
                $out[$part+'File']=$file
            }
            $Run.snapshots.Add(@{source=$Value;value=$out})
            return $out
        }
        'Comparison' {
            $out=Select-GcuEvidenceFields $Value @('matched','phase')
            $out.differences=@(foreach($difference in $Value.differences){if($difference -isnot [string]){throw 'Invalid difference path.'};$difference})
            return $out
        }
        'Timing' {
            return Select-GcuEvidenceFields $Value @('kind','startedTick','completedTick','startedAtUtc','completedAtUtc')
        }
        'Observation' {
            $out=Select-GcuEvidenceFields $Value @('valid','serviceOnly','identity','identityBefore','identityAfter','requestCorrelated','serviceFreshnessConfirmed','receivedStartTick','receivedEndTick','retained')
            foreach($name in @('before','after')){
                if($null -ne $Value.$name){$out[$name]=ConvertTo-GcuEvidenceProjection $Run State $Value.$name $Prefix}
            }
            $out.observedStates=@(foreach($state in $Value.observedStates){ConvertTo-GcuEvidenceProjection $Run State $state $Prefix})
            $out.firmware=@(foreach($reading in $Value.firmware){if($reading -isnot [int] -and $reading -isnot [long]){throw 'Invalid firmware evidence value.'};$reading})
            $out.snapshot=ConvertTo-GcuEvidenceProjection $Run Snapshot $Value.snapshot $Prefix
            if($null -ne $Value.comparison){$out.comparison=ConvertTo-GcuEvidenceProjection $Run Comparison $Value.comparison $Prefix}
            if($null -ne $Value.differences){$out.differences=(ConvertTo-GcuEvidenceProjection $Run Comparison @{differences=$Value.differences} $Prefix).differences}
            if($null -ne $Value.timings){$out.timings=@(foreach($timing in $Value.timings){ConvertTo-GcuEvidenceProjection $Run Timing $timing $Prefix})}
            return $out
        }
        'Result' {
            if($Value.inputKind -cnotin @('offline_simulation','field_diagnostic')){throw 'Unknown diagnostic source.'}
            if(($Value.inputKind -ceq 'field_diagnostic' -and $Value.status -ceq 'simulated_completed') -or ($Value.inputKind -ceq 'offline_simulation' -and $Value.status -ceq 'diagnostic_completed')){throw 'Diagnostic status does not match its source.'}
            foreach($name in @('hardwareVerified','recoveryConfirmed','FormalEligible','ConcurrencyVerified','requestCorrelated','serviceFreshnessConfirmed')){
                if($Value.$name -isnot [bool] -or $Value.$name){throw 'Evidence must not upgrade simulation verification.'}
            }
            $out=Select-GcuEvidenceFields $Value @('inputKind','status','recovery','applyAttempted','restoreAttempted','evidenceComplete','closed',
                'hardwareVerified','recoveryConfirmed','FormalEligible','ConcurrencyVerified','requestCorrelated','serviceFreshnessConfirmed','fullServiceMemoryRecovery')
            $out.errors=@(foreach($errorCode in $Value.errors){if($errorCode -isnot [string]){throw 'Invalid flow error code.'};$errorCode})
            $out.sessionError=if($null -ne $Value.sessionError){
                $failure=Select-GcuEvidenceFields $Value.sessionError @('stage','category','exceptionType','scriptFile','lineNumber')
                $failure.scriptFile=[IO.Path]::GetFileName($failure.scriptFile)
                $failure
            }else{$null}
            if($null -ne $Value.work){
                $work=Select-GcuEvidenceFields $Value.work @('started','settled','cleanupConfirmed','measurementCompleted','cancelled')
                foreach($name in @('started','settled','cleanupConfirmed','measurementCompleted','cancelled')){if($work[$name] -isnot [bool]){throw 'Invalid CPU settlement.'}}
                $work.errors=@(foreach($errorCode in $Value.work.errors){if($errorCode -isnot [string]){throw 'Invalid CPU work error.'};$errorCode})
                $work.workerResult=if($null -ne $Value.work.workerResult){Select-GcuEvidenceFields $Value.work.workerResult @('path','sha256')}else{$null}
                if($null -ne $Value.work.diagnosticUsable){
                    if($Value.work.diagnosticUsable -isnot [bool] -or $Value.work.stopReason -notin @($null,'begin_budget','total_budget','thermal','manual_or_parent','telemetry_error','process_exit')){throw 'Invalid monster settlement.'}
                    $work.diagnosticUsable=$Value.work.diagnosticUsable;$work.stopReason=$Value.work.stopReason
                }
                $out.work=$work
            }
            $out.observations=[ordered]@{}
            if($null -ne $Value.observations){
                $names=if($Value.observations -is [Collections.IDictionary]){@($Value.observations.Keys)}else{@($Value.observations.PSObject.Properties.Name)}
                foreach($name in $names){
                    if($name -cnotmatch '\A(?:Baseline|Applied|BeforeRestore|Restored|Wait[0-9]+|(?:Apply|Restore)(?:Identity|Pending[0-9]+))\z'){throw 'Unknown observation stage.'}
                    $out.observations[$name]=ConvertTo-GcuEvidenceProjection $Run Observation $Value.observations.$name $Prefix
                }
            }
            return $out
        }
        'Protocol' {
            $trace=@(foreach($item in $Value){
                $out=Select-GcuEvidenceFields $item @('kind','packetId','startedTick','completedTick','startedAtUtc','completedAtUtc','receivedAtUtc')
                if($out.kind -cnotin @('connect','subscribe','publish','pubrel','disconnect','pingreq','receive_Connack','receive_Suback','receive_Pubrec','receive_Pubcomp','receive_Status','receive_Pingresp')){throw 'Unsupported protocol trace kind.'}
                if($out.packetId -isnot [int] -and $out.packetId -isnot [long]){throw 'Invalid trace packet id.'}
                if($out.packetId -lt 0 -or $out.packetId -gt 65535){throw 'Invalid trace packet id.'}
                $out
            })
            return ,$trace
        }
        'Request' {
            $out=Select-GcuEvidenceFields $Value @('PL1')
            if($out.PL1 -cnotin @('60','75','80')){throw 'Unknown fixed request.'}
            return $out
        }
    }
}

function New-GcuEvidenceRun {
    param([Parameter(Mandatory)][Guid]$RunId)
    $path=Join-Path $script:GcuEvidenceResults $RunId.ToString('N')
    Assert-GcuEvidencePath $path
    [void][IO.Directory]::CreateDirectory($path)
    $marker=[Text.Encoding]::UTF8.GetBytes($RunId.ToString('D'))
    Write-GcuEvidenceFile (Join-Path $path 'started.once') $marker
    return [pscustomobject]@{runId=$RunId.ToString('D');path=$path;sequence=[long]0;cancelled=$false;snapshots=[Collections.Generic.List[object]]::new()}
}

function Write-GcuRunEvidence {
    param([Parameter(Mandatory)]$Run,[Parameter(Mandatory)][string]$Stage,[Parameter(Mandatory)][AllowNull()][AllowEmptyCollection()]$Value)
    if($Stage -cnotmatch '\A(?:Baseline|Applied|BeforeRestore|Restored|BeforeApply|BeforeRestoreRequest|Finished|Wait[0-9]+|Protocol|(?:Apply|Restore)(?:Identity|Pending[0-9]+))\z'){throw 'Unknown evidence stage.'}
    Assert-GcuEvidenceRun $Run
    $completion=Join-Path $Run.path 'completion.json';Assert-GcuEvidencePath $completion
    if([IO.File]::Exists($completion)){throw 'Evidence run is already complete.'}
    $Run.sequence++
    $prefix=('{0:D6}-{1}' -f $Run.sequence,$Stage)
    $kind=switch($Stage){'Finished'{'Result'}'Protocol'{'Protocol'}{$_ -in @('BeforeApply','BeforeRestoreRequest')}{'Request'}default{'Observation'}}
    $projection=ConvertTo-GcuEvidenceProjection $Run $kind $Value $prefix
    $record=[ordered]@{runId=$Run.runId;stage=$Stage;recordedAtUtc=[DateTimeOffset]::UtcNow.ToString('O');monotonicTick=[Diagnostics.Stopwatch]::GetTimestamp();value=$projection}
    $path=Join-Path $Run.path ($prefix+'.json')
    Write-GcuEvidenceFile $path ([Text.Encoding]::UTF8.GetBytes((ConvertTo-Json -InputObject $record -Depth 50)))
    return $path
}

function Test-GcuRunCancellation {
    param([Parameter(Mandatory)]$Run)
    Assert-GcuEvidenceRun $Run
    $path=Join-Path $Run.path 'cancel.request';Assert-GcuEvidencePath $path
    if([IO.Directory]::Exists($path)){throw 'Cancellation marker must be a regular file.'}
    if([IO.File]::Exists($path)){$Run.cancelled=$true}
    return [bool]$Run.cancelled
}

function Complete-GcuEvidenceRun {
    param([Parameter(Mandatory)]$Run,[Parameter(Mandatory)]$Result)
    Assert-GcuEvidenceRun $Run
    $path=Join-Path $Run.path 'completion.json';Assert-GcuEvidencePath $path
    if([IO.File]::Exists($path)){throw 'Evidence run is already complete.'}
    $projection=ConvertTo-GcuEvidenceProjection $Run Result $Result 'completion'
    $record=[ordered]@{runId=$Run.runId;stage='Finished';recordedAtUtc=[DateTimeOffset]::UtcNow.ToString('O');monotonicTick=[Diagnostics.Stopwatch]::GetTimestamp();value=$projection}
    Write-GcuEvidenceFile $path ([Text.Encoding]::UTF8.GetBytes((ConvertTo-Json -InputObject $record -Depth 50)))
    return [pscustomobject]@{persisted=$true;path=$path}
}
