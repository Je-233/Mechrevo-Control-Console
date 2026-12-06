function Select-GcuStatusWindow {
    param([Parameter(Mandatory)][AllowEmptyCollection()][object[]]$Frames,
        [Parameter(Mandatory)][long]$QuerySentTick,[Parameter(Mandatory)][long]$DeadlineTick)
    if($QuerySentTick -lt 0 -or $DeadlineTick -lt $QuerySentTick){throw 'Invalid observation window.'}
    $observed=[Collections.Generic.List[object]]::new();$candidate=$null;$ambiguous=$false;$lastEnd=[long]-1
    foreach($frame in $Frames){
        foreach($name in @('startedTick','completedTick')){
            if(($frame.$name -isnot [int] -and $frame.$name -isnot [long]) -or $frame.$name -lt 0){throw 'Invalid frame tick.'}
        }
        foreach($name in @('retained','duplicate','complete')){if($frame.$name -isnot [bool]){throw 'Invalid frame flag.'}}
        if($frame.completedTick -lt $frame.startedTick -or $frame.startedTick -lt $lastEnd){$ambiguous=$true}
        $lastEnd=$frame.completedTick
        if($null -ne $frame.report){$observed.Add($frame.report)}
        if($frame.completedTick -le $QuerySentTick -or $frame.retained -or $frame.duplicate){continue}
        if($frame.startedTick -le $QuerySentTick -or -not $frame.complete -or $null -eq $frame.report){$ambiguous=$true;continue}
        if($frame.completedTick -gt $DeadlineTick){continue}
        if($null -eq $candidate){$candidate=$frame.report}else{$ambiguous=$true}
    }
    return [pscustomobject]@{
        status=$(if($null -ne $candidate -and -not $ambiguous){'candidate_received'}else{'unconfirmed'})
        candidate=$candidate;observedReports=$observed.ToArray();requestCorrelated=$false;serviceFreshnessConfirmed=$false
    }
}
