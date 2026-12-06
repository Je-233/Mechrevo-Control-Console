. (Join-Path $PSScriptRoot 'TestSupport.ps1')
$implementation=Join-Path $PSScriptRoot 'StatusWindow.ps1'
if(Test-Path -LiteralPath $implementation){. $implementation}
function Frame([long]$Start,[long]$End,[string]$Value='first',[bool]$Retained=$false,[bool]$Duplicate=$false){
    [pscustomobject]@{startedTick=$Start;completedTick=$End;retained=$Retained;duplicate=$Duplicate;complete=$true;report=@{value=$Value}}
}
Check 'first candidate selected without searching for a preferred report' {
    $r=Select-GcuStatusWindow -Frames @((Frame 11 12 'unexpected'),(Frame 13 14 'expected')) -QuerySentTick 10 -DeadlineTick 30
    Assert ($r.candidate.value -ceq 'unexpected');Assert ($r.status -ceq 'unconfirmed');Assert ($r.observedReports.Count -eq 2)
}
Check 'known queued retained and repeated frames cannot become a candidate' {
    $r=Select-GcuStatusWindow -Frames @((Frame 1 2 'queued'),(Frame 11 12 'retained' $true),(Frame 13 14 'duplicate' $false $true),(Frame 15 16 'new')) -QuerySentTick 10 -DeadlineTick 30
    Assert ($r.status -ceq 'candidate_received');Assert ($r.candidate.value -ceq 'new')
    Assert (-not $r.requestCorrelated -and -not $r.serviceFreshnessConfirmed)
    Assert ($r.observedReports.Count -eq 4)
}
Check 'cross-boundary or incomplete frame prevents confirmed observation' {
    $cross=Frame 9 11;$incomplete=Frame 11 12;$incomplete.complete=$false
    foreach($frame in @($cross,$incomplete)){
        $r=Select-GcuStatusWindow -Frames @($frame,(Frame 13 14)) -QuerySentTick 10 -DeadlineTick 30
        Assert ($r.status -ceq 'unconfirmed')
    }
}
Check 'deadline expiry and reordered receive sequence are unconfirmed' {
    foreach($frames in @(@((Frame 31 32)),@((Frame 12 14),(Frame 11 13)))){
        Assert ((Select-GcuStatusWindow -Frames $frames -QuerySentTick 10 -DeadlineTick 30).status -ceq 'unconfirmed')
    }
}
Check 'delayed generated report cannot be claimed correlated' {
    $r=Select-GcuStatusWindow -Frames @((Frame 11 12 'possibly-old')) -QuerySentTick 10 -DeadlineTick 30
    Assert ($r.status -ceq 'candidate_received');Assert (-not $r.requestCorrelated -and -not $r.serviceFreshnessConfirmed)
}
Finish-Tests
