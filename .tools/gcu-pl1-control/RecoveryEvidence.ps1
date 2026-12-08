#Requires -Version 7.5
. (Join-Path $PSScriptRoot 'RunEvidence.ps1')
$script:GcuRecoveryChecks=Join-Path $PSScriptRoot 'recovery-checks'

function ConvertTo-GcuRecoveryError($Record,[string]$Stage,[string]$Category) {
    [pscustomobject]@{
        stage=$Stage;category=$Category;exceptionType=$Record.Exception.GetType().FullName
        scriptFile=[IO.Path]::GetFileName($Record.InvocationInfo.ScriptName);lineNumber=[int]$Record.InvocationInfo.ScriptLineNumber
    }
}

function New-GcuRecoveryCheck([Guid]$CheckId,$Source) {
    $path=Join-Path $script:GcuRecoveryChecks $CheckId.ToString('N');Assert-GcuEvidencePath $path
    [void][IO.Directory]::CreateDirectory($path)
    Write-GcuEvidenceFile (Join-Path $path 'started.once') ([Text.Encoding]::UTF8.GetBytes($CheckId.ToString('D')))
    $check=[pscustomobject]@{checkId=$CheckId.ToString('D');sourceRunId=$Source.runId;path=$path;sequence=0;cancelled=$false;snapshots=[Collections.Generic.List[object]]::new()}
    Write-GcuEvidenceFile (Join-Path $path 'source.json') ([Text.Encoding]::UTF8.GetBytes((@{schemaVersion=2;checkId=$check.checkId;sourceRunId=$check.sourceRunId;baselinePl1=$Source.baselinePl1;appliedPl1=$Source.appliedPl1;files=$Source.files}|ConvertTo-Json -Depth 8)))
    return $check
}

function Test-GcuRecoveryCancellation($Check) {
    $path=Join-Path $Check.path 'cancel.request';Assert-GcuEvidencePath $path
    if([IO.Directory]::Exists($path)){throw 'Cancellation marker must be a file.'}
    if([IO.File]::Exists($path)){$Check.cancelled=$true}
    return $Check.cancelled
}

function Write-GcuRecoveryEvidence($Check,[ValidateSet('Current','BeforeRestoreRequest','Restored','Protocol','Finished')][string]$Stage,$Value,[switch]$Completion) {
    $Check.sequence++
    $prefix=('{0:D6}-{1}' -f $Check.sequence,$Stage)
    switch($Stage) {
        {$_ -in @('Current','Restored')} {
            $projection=ConvertTo-GcuEvidenceProjection $Check Observation $Value $prefix
            $projection.firmwareClosed=if($Value.firmwareClosed -is [bool]){$Value.firmwareClosed}else{$null}
        }
        'BeforeRestoreRequest' {
            $projection=Select-GcuEvidenceFields $Value @('PL1','identity','matched','cancelled')
            $projection.observedStates=@(foreach($state in $Value.observedStates){ConvertTo-GcuEvidenceProjection $Check State $state $prefix})
        }
        'Protocol' {$projection=ConvertTo-GcuEvidenceProjection $Check Protocol $Value $prefix}
        'Finished' {
            $projection=Select-GcuEvidenceFields $Value @('inputKind','status','recovery','restoreAttempted','cancelled','closed','evidenceComplete','hardwareVerified','recoveryConfirmed','FormalEligible','ConcurrencyVerified','requestCorrelated','serviceFreshnessConfirmed','fullServiceMemoryRecovery')
            $projection.errors=@(foreach($errorInfo in $Value.errors){Select-GcuEvidenceFields $errorInfo @('stage','category','exceptionType','scriptFile','lineNumber')})
            $projection.observations=[ordered]@{}
            foreach($name in $Value.observations.Keys){
                $projection.observations[$name]=ConvertTo-GcuEvidenceProjection $Check Observation $Value.observations[$name] $prefix
                $projection.observations[$name].firmwareClosed=if($Value.observations[$name].firmwareClosed -is [bool]){$Value.observations[$name].firmwareClosed}else{$null}
            }
        }
    }
    $record=[ordered]@{checkId=$Check.checkId;sourceRunId=$Check.sourceRunId;stage=$Stage;recordedAtUtc=[DateTimeOffset]::UtcNow.ToString('O');value=$projection}
    $name=if($Completion){'completion.json'}else{$prefix+'.json'}
    Write-GcuEvidenceFile (Join-Path $Check.path $name) ([Text.Encoding]::UTF8.GetBytes(($record|ConvertTo-Json -Depth 50)))
}
