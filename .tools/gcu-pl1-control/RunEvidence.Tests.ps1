#Requires -Version 7.5
$ErrorActionPreference='Stop'
$testRoot=Join-Path $PSScriptRoot ('evidence/session-adapter/'+[Guid]::NewGuid().ToString('N'))
$runtime=Join-Path $testRoot 'runtime'
[void][IO.Directory]::CreateDirectory($runtime)
$env:TEMP=$runtime;$env:TMP=$runtime;$env:PSModuleAnalysisCachePath=Join-Path $runtime 'module.cache'
$env:LOCALAPPDATA=$runtime;$env:APPDATA=$runtime;$env:XDG_CACHE_HOME=$runtime;$env:XDG_CONFIG_HOME=$runtime;$env:XDG_DATA_HOME=$runtime
$env:DOTNET_CLI_HOME=$runtime;$env:NUGET_PACKAGES=Join-Path $runtime 'packages'
$env:POWERSHELL_TELEMETRY_OPTOUT='1';$env:POWERSHELL_UPDATECHECK='Off'
. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'ProfileSnapshot.ps1')
. (Join-Path $PSScriptRoot 'OfflineFlow.ps1')
$implementation=Join-Path $PSScriptRoot 'RunEvidence.ps1'
if([IO.File]::Exists($implementation)){
    $evidenceModule=New-Module -ArgumentList $implementation -ScriptBlock {
        param($source)
        . $source
        Export-ModuleMember -Function New-GcuEvidenceRun,Write-GcuRunEvidence,Test-GcuRunCancellation,Complete-GcuEvidenceRun
    }
    $productionResults=& $evidenceModule { $script:GcuEvidenceResults }
    # Only the private module directory is redirected; the public API has no output-path option.
    & $evidenceModule {param($path) $script:GcuEvidenceResults=Join-Path $path 'results'} $testRoot
    Import-Module $evidenceModule
}
function Evidence-State([int]$Pl1=80){
    [ordered]@{OperatingMode=1;OfficeProfileIndex=0;GamingProfileIndex=0;TurboProfileIndex=0;ProfileName='Mode1_Profile1'
        CPU_PL1=$Pl1;CPU_PL1Minimum=10;CPU_PL1Maximum=80;CPU_PL2=80;CPU_PL2Minimum=10;CPU_PL2Maximum=80
        CPU_PL4=165;CPU_PL4Minimum=10;CPU_PL4Maximum=165;CPU_AmdSPL=55;CPU_AmdSPPT=55}
}
function Evidence-Observation([int]$Pl1=80){
    $report=@{service=@{code='replayed_status';operatingMode=1;fields=(Evidence-State $Pl1)}}
    ConvertTo-GcuObservation -Before $report -After $report -Snapshot (Snapshot $Pl1) -Firmware @($Pl1,80,165) -FirmwareClosed $true -Identity 'synthetic-service-instance'
}
function Evidence-Result {
    [pscustomobject]@{inputKind='offline_simulation';status='failed';recovery='unconfirmed';applyAttempted=$true;restoreAttempted=$false
        evidenceComplete=$false;closed=$false;errors=@('observe:Restored');observations=[ordered]@{Baseline=(Evidence-Observation)}
        hardwareVerified=$false;recoveryConfirmed=$false;FormalEligible=$false;ConcurrencyVerified=$false
        requestCorrelated=$false;serviceFreshnessConfirmed=$false;fullServiceMemoryRecovery='unconfirmed'}
}
function Evidence-Records($Run){
    @(Get-ChildItem -LiteralPath $Run.path -Filter '*-*.json' -File | Sort-Object Name | ForEach-Object {
        Get-Content -LiteralPath $_.FullName -Raw | ConvertFrom-Json -Depth 60 -DateKind String
    })
}
function Assert-SameBytes([byte[]]$Expected,[byte[]]$Actual){Assert ([Convert]::ToHexString($Expected) -ceq [Convert]::ToHexString($Actual))}

Check 'fixed production directory and four planned functions' {
    Assert ($productionResults -ceq [IO.Path]::GetFullPath((Join-Path $PSScriptRoot 'results')))
    foreach($name in @('New-GcuEvidenceRun','Write-GcuRunEvidence','Test-GcuRunCancellation','Complete-GcuEvidenceRun')){Assert ($null -ne (Get-Command $name))}
    Assert (-not (Get-Command New-GcuEvidenceRun).Parameters.ContainsKey('Path'))
}
Check 'RunId is exclusive and started marker never changes' {
    $id=[Guid]::NewGuid();$run=New-GcuEvidenceRun $id
    $marker=Join-Path $run.path 'started.once';$original=[IO.File]::ReadAllBytes($marker)
    Assert ($run.runId -eq $id);Assert ($run.sequence -eq 0);Assert (-not $run.cancelled)
    Assert ($run.path -ceq (Join-Path $testRoot ('results/'+$id.ToString('N'))))
    Assert-Rejected {New-GcuEvidenceRun $id}
    Assert-SameBytes $original ([IO.File]::ReadAllBytes($marker))
}
Check 'sequential records carry identity UTC monotonic time and fixed requests' {
    $run=New-GcuEvidenceRun ([Guid]::NewGuid())
    $null=Write-GcuRunEvidence $run BeforeApply @{PL1='75';Password='NEVER_SAVE_THIS'}
    $null=Write-GcuRunEvidence $run BeforeRestoreRequest @{PL1='80'}
    $records=Evidence-Records $run
    Assert ($records.Count -eq 2);Assert ($run.sequence -eq 2)
    Assert ($records[0].runId -eq $run.runId);Assert ($records[0].stage -ceq 'BeforeApply')
    Assert ($records[0].value.PL1 -ceq '75');Assert ($records[1].value.PL1 -ceq '80')
    Assert ($records[0].monotonicTick -gt 0);Assert ($records[1].monotonicTick -ge $records[0].monotonicTick)
    Assert ([DateTimeOffset]::Parse($records[0].recordedAtUtc).Offset -eq [TimeSpan]::Zero)
    Assert ($null -eq $records[0].value.Password)
}
Check 'full observation preserves states firmware comparison and binary references' {
    $run=New-GcuEvidenceRun ([Guid]::NewGuid());$value=Evidence-Observation
    $value.snapshot=ConvertFrom-GcuProfileBytes (Bytes ((Profile)+"`r`n")) ([byte[]]@(0,255,128,10))
    $extra=Evidence-State;$extra.CPU_AmdSPL=54;$value.observedStates+=@($extra)
    $value | Add-Member comparison ([pscustomobject]@{matched=$false;phase='Applied';differences=@('/CPU/PL1','MainOption:sha256')})
    $value | Add-Member identityBefore 'before-instance'
    $value | Add-Member identityAfter 'after-instance'
    $value | Add-Member timings @(@{kind='snapshot';startedTick=10L;completedTick=20L;startedAtUtc=[DateTimeOffset]::UtcNow;completedAtUtc=[DateTimeOffset]::UtcNow})
    $null=Write-GcuRunEvidence $run Baseline $value
    $saved=(Evidence-Records $run)[0].value
    Assert ($saved.before.CPU_PL1 -eq 80);Assert ($saved.after.ProfileName -ceq 'Mode1_Profile1')
    Assert ($saved.observedStates.Count -eq 3);Assert ($saved.observedStates[2].CPU_AmdSPL -eq 54)
    Assert (($saved.firmware -join ',') -ceq '80,80,165');Assert ($saved.identity -ceq $value.identity)
    Assert (-not $saved.comparison.matched);Assert ($saved.comparison.differences.Count -eq 2)
    Assert ($saved.identityBefore -ceq 'before-instance');Assert ($saved.identityAfter -ceq 'after-instance')
    Assert ($saved.timings.Count -eq 1);Assert ($saved.timings[0].startedTick -eq 10);Assert ($saved.timings[0].completedTick -eq 20)
    Assert ($null -eq $saved.snapshot.nodes);Assert ($null -eq $saved.snapshot.profileBytes)
    Assert-SameBytes $value.snapshot.profileBytes ([IO.File]::ReadAllBytes((Join-Path $run.path $saved.snapshot.profileFile)))
    Assert-SameBytes $value.snapshot.mainOptionBytes ([IO.File]::ReadAllBytes((Join-Path $run.path $saved.snapshot.mainOptionFile)))
    Assert ($saved.snapshot.profileSha256 -ceq $value.snapshot.profileSha256)
    Assert ($saved.snapshot.mainOptionSha256 -ceq $value.snapshot.mainOptionSha256)
}
Check 'service-only waiting retains observed states without inventing snapshot or firmware' {
    $run=New-GcuEvidenceRun ([Guid]::NewGuid())
    $value=@{valid=$false;serviceOnly=$true;observedStates=@((Evidence-State 75));identity='synthetic-service-instance';firmware=@();snapshot=$null;receivedStartTick=40L;receivedEndTick=50L}
    $null=Write-GcuRunEvidence $run Wait0 $value
    $saved=(Evidence-Records $run)[0].value
    Assert $saved.serviceOnly;Assert (-not $saved.valid);Assert ($saved.observedStates[0].CPU_PL1 -eq 75)
    Assert ($saved.firmware.Count -eq 0);Assert ($null -eq $saved.snapshot)
    Assert ($saved.receivedStartTick -eq 40);Assert ($saved.receivedEndTick -eq 50)
    Assert (@(Get-ChildItem -LiteralPath $run.path -Filter '*.bin').Count -eq 0)
}
Check 'null failed observation is retained' {
    $run=New-GcuEvidenceRun ([Guid]::NewGuid());$null=Write-GcuRunEvidence $run Restored $null
    Assert ($null -eq (Evidence-Records $run)[0].value)
}
Check 'empty MainOption binary is retained' {
    $run=New-GcuEvidenceRun ([Guid]::NewGuid());$value=Evidence-Observation
    $value.snapshot=ConvertFrom-GcuProfileBytes (Bytes (Profile)) ([byte[]]@())
    $null=Write-GcuRunEvidence $run Baseline $value
    $saved=(Evidence-Records $run)[0].value.snapshot
    Assert ([IO.File]::ReadAllBytes((Join-Path $run.path $saved.mainOptionFile)).Length -eq 0)
}
Check 'snapshot digest mismatch fails visibly before writing bytes' {
    $run=New-GcuEvidenceRun ([Guid]::NewGuid());$value=Evidence-Observation;$value.snapshot.profileSha256=('0'*64)
    Assert-Rejected {Write-GcuRunEvidence $run Baseline $value}
    Assert (@(Get-ChildItem -LiteralPath $run.path -Filter '*.bin').Count -eq 0)
}
Check 'only known stages accepted and traversal never becomes a path' {
    $run=New-GcuEvidenceRun ([Guid]::NewGuid())
    foreach($stage in @('../escape','Protocol/escape','C:\escape','Wait-1','Wait0/escape','Anything','Baseline.json')){
        Assert-Rejected {Write-GcuRunEvidence $run $stage @{PL1='75'}}
    }
    Assert ($run.sequence -eq 0);Assert ((Evidence-Records $run).Count -eq 0)
}
Check 'sequence collisions fail without changing original evidence' {
    $run=New-GcuEvidenceRun ([Guid]::NewGuid());$null=Write-GcuRunEvidence $run BeforeApply @{PL1='75'}
    $file=Get-ChildItem -LiteralPath $run.path -Filter '*-BeforeApply.json';$original=[IO.File]::ReadAllBytes($file.FullName)
    $run.sequence=0;Assert-Rejected {Write-GcuRunEvidence $run BeforeApply @{PL1='75'}}
    Assert-SameBytes $original ([IO.File]::ReadAllBytes($file.FullName))
}
Check 'cancellation is isolated and latched without deleting marker' {
    $first=New-GcuEvidenceRun ([Guid]::NewGuid());$second=New-GcuEvidenceRun ([Guid]::NewGuid())
    Assert (-not (Test-GcuRunCancellation $first));Assert (-not (Test-GcuRunCancellation $second))
    [IO.File]::WriteAllText((Join-Path $first.path 'cancel.request'),'cancel')
    Assert (Test-GcuRunCancellation $first);Assert $first.cancelled;Assert (-not (Test-GcuRunCancellation $second))
    [IO.File]::WriteAllText((Join-Path $first.path 'cancel.request'),'')
    Assert (Test-GcuRunCancellation $first);Assert $first.cancelled
}
Check 'only regular cancellation files count' {
    $run=New-GcuEvidenceRun ([Guid]::NewGuid());[void][IO.Directory]::CreateDirectory((Join-Path $run.path 'cancel.request'))
    Assert-Rejected {Test-GcuRunCancellation $run}
}
Check 'completion retains failure and is exclusive' {
    $run=New-GcuEvidenceRun ([Guid]::NewGuid());$result=Evidence-Result
    $null=Write-GcuRunEvidence $run Finished $result;$null=Complete-GcuEvidenceRun $run $result
    $path=Join-Path $run.path 'completion.json';$original=[IO.File]::ReadAllBytes($path)
    $saved=Get-Content -LiteralPath $path -Raw|ConvertFrom-Json -Depth 60
    Assert ($saved.value.status -ceq 'failed');Assert ($saved.value.recovery -ceq 'unconfirmed')
    Assert (-not $saved.value.evidenceComplete);Assert ($saved.value.errors[0] -ceq 'observe:Restored')
    Assert ($saved.value.observations.Baseline.before.CPU_PL1 -eq 80)
    Assert (@(Get-ChildItem -LiteralPath $run.path -Filter '*.bin').Count -eq 2)
    Assert ($saved.value.observations.Baseline.snapshot.profileFile -ceq (Evidence-Records $run)[0].value.observations.Baseline.snapshot.profileFile)
    Assert ($result.status -ceq 'failed');Assert ($result.inputKind -ceq 'offline_simulation')
    Assert-Rejected {Complete-GcuEvidenceRun $run $result}
    Assert-Rejected {Write-GcuRunEvidence $run BeforeApply @{PL1='75'}}
    Assert-SameBytes $original ([IO.File]::ReadAllBytes($path))
}
Check 'completion rejects unknown or upgraded verification results' {
    foreach($flag in @('inputKind','hardwareVerified','recoveryConfirmed','FormalEligible','ConcurrencyVerified','requestCorrelated','serviceFreshnessConfirmed')){
        $run=New-GcuEvidenceRun ([Guid]::NewGuid());$result=Evidence-Result
        if($flag -eq 'inputKind'){$result.$flag='live'}else{$result.$flag=$true}
        Assert-Rejected {Complete-GcuEvidenceRun $run $result}
        Assert (-not [IO.File]::Exists((Join-Path $run.path 'completion.json')))
    }
}
Check 'diagnostic evidence rejects mixed simulation and field success labels' {
    foreach($kind in @('field_diagnostic','offline_simulation')){
        $run=New-GcuEvidenceRun ([Guid]::NewGuid());$result=Evidence-Result
        $result.inputKind=$kind;$result.status=if($kind -ceq 'field_diagnostic'){'simulated_completed'}else{'diagnostic_completed'}
        Assert-Rejected {Complete-GcuEvidenceRun $run $result}
    }
}
Check 'safe protocol trace drops credentials raw CONNECT and unknown fields' {
    $run=New-GcuEvidenceRun ([Guid]::NewGuid())
    $trace=@{kind='connect';packetId=0;startedAtUtc='2026-12-04T00:00:00Z';startedTick=12L;completedTick=$null;completedAtUtc=$null
        username='NEVER_SAVE_THIS';password='NEVER_SAVE_THIS';bytes=(Bytes 'NEVER_SAVE_THIS');connectBytes=(Bytes 'NEVER_SAVE_THIS');payload=@{secret='NEVER_SAVE_THIS'}}
    $null=Write-GcuRunEvidence $run Protocol @($trace,@{kind='receive_Connack';packetId=0;startedTick=13L;completedTick=14L;receivedAtUtc='2026-12-04T00:00:01Z'})
    $saved=(Evidence-Records $run)[0].value
    Assert ($saved.Count -eq 2);Assert ($saved[0].kind -ceq 'connect');Assert ($saved[0].packetId -eq 0);Assert ($saved[0].startedAtUtc -ceq $trace.startedAtUtc)
    Assert ($saved[0].startedTick -eq 12);Assert ($null -eq $saved[0].bytes);Assert ($null -eq $saved[0].completedTick)
    Assert ($saved[1].receivedAtUtc -ceq '2026-12-04T00:00:01Z')
    Assert (-not ([IO.File]::ReadAllText((Get-ChildItem -LiteralPath $run.path -Filter '*-Protocol.json').FullName).Contains('NEVER_SAVE_THIS')))
}
Check 'protocol arbitrary objects and nested credential values rejected' {
    $run=New-GcuEvidenceRun ([Guid]::NewGuid())
    Assert-Rejected {Write-GcuRunEvidence $run Protocol ([byte[]]@(16,0))}
    Assert-Rejected {Write-GcuRunEvidence $run Protocol @{kind=@{password='NEVER_SAVE_THIS'};packetId=1}}
    Assert-Rejected {Write-GcuRunEvidence $run Protocol @{kind='NEVER_SAVE_THIS';packetId=1}}
}
Check 'nested observation and result unknown data never reaches disk' {
    $run=New-GcuEvidenceRun ([Guid]::NewGuid());$result=Evidence-Result
    $result|Add-Member password 'NEVER_SAVE_THIS';$result.observations.Baseline|Add-Member credentials @{password='NEVER_SAVE_THIS'}
    $result.observations.Baseline.before.Password='NEVER_SAVE_THIS'
    $result.observations.Baseline.snapshot|Add-Member connectBytes (Bytes 'NEVER_SAVE_THIS')
    $null=Complete-GcuEvidenceRun $run $result
    foreach($file in Get-ChildItem -LiteralPath $run.path -File){Assert (-not [Text.Encoding]::UTF8.GetString([IO.File]::ReadAllBytes($file.FullName)).Contains('NEVER_SAVE_THIS'))}
}
Check 'forged run path cannot redirect any operation' {
    $run=New-GcuEvidenceRun ([Guid]::NewGuid());$run.path=Join-Path $testRoot 'escape'
    Assert-Rejected {Write-GcuRunEvidence $run BeforeApply @{PL1='75'}}
    Assert-Rejected {Test-GcuRunCancellation $run}
    Assert-Rejected {Complete-GcuEvidenceRun $run (Evidence-Result)}
    Assert (-not [IO.Directory]::Exists($run.path))
}
Check 'existing record lock exposes write failure' {
    $run=New-GcuEvidenceRun ([Guid]::NewGuid());$null=Write-GcuRunEvidence $run BeforeApply @{PL1='75'}
    $file=Get-ChildItem -LiteralPath $run.path -Filter '*-BeforeApply.json';$run.sequence=0
    $locked=[IO.File]::Open($file.FullName,[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::None)
    try {Assert-Rejected {Write-GcuRunEvidence $run BeforeApply @{PL1='75'}}} finally {$locked.Dispose()}
}
Check 'reparse run and cancellation target rejected without following link' {
    $id=[Guid]::NewGuid();$target=Join-Path $testRoot ([Guid]::NewGuid().ToString('N'))
    [void][IO.Directory]::CreateDirectory($target)
    $link=Join-Path $testRoot ('results/'+$id.ToString('N'))
    $null=New-Item -ItemType Junction -Path $link -Target $target
    Assert-Rejected {New-GcuEvidenceRun $id}
    Assert (-not [IO.File]::Exists((Join-Path $target 'started.once')))
    $run=New-GcuEvidenceRun ([Guid]::NewGuid())
    $null=New-Item -ItemType Junction -Path (Join-Path $run.path 'cancel.request') -Target $target
    Assert-Rejected {Test-GcuRunCancellation $run}
}
Check 'existing OfflineFlow stages serialize through real callbacks' {
    $script:flowEvidenceRun=New-GcuEvidenceRun ([Guid]::NewGuid())
    $result=Invoke-GcuOfflineFlow @{
        Observe={param($stage) Evidence-Observation $(if($stage -in @('Applied','BeforeRestore')){75}else{80})}
        Send={param($request)};Wait={param($seconds) Evidence-Observation 75};Cancelled={param($stage) Test-GcuRunCancellation $script:flowEvidenceRun}
        Record={param($stage,$value) Write-GcuRunEvidence $script:flowEvidenceRun $stage $value};Close={}
    }
    $null=Complete-GcuEvidenceRun $script:flowEvidenceRun $result
    Assert ($result.status -ceq 'simulated_completed');Assert $result.evidenceComplete
    $records=Evidence-Records $script:flowEvidenceRun
    Assert ($records.Count -eq 8);Assert ($records[-1].value.status -ceq 'simulated_completed')
    Assert (-not $records[-1].value.hardwareVerified);Assert (-not $records[-1].value.recoveryConfirmed)
}
Check 'Finished and completion retain only the five safe session error fields and basename' {
    $run=New-GcuEvidenceRun ([Guid]::NewGuid());$result=Evidence-Result
    $result|Add-Member sessionError ([pscustomobject]@{
        stage='receive';category='receive_failed';exceptionType='System.IO.IOException'
        scriptFile=(Join-Path $PSScriptRoot 'NEVER_SAVE_THIS/Read.ps1');lineNumber=23
        message='NEVER_SAVE_THIS';stack='NEVER_SAVE_THIS';password='NEVER_SAVE_THIS';fullPath='NEVER_SAVE_THIS'
        transport=@{password='NEVER_SAVE_THIS'};bytes=(Bytes 'NEVER_SAVE_THIS')
    })
    $null=Write-GcuRunEvidence $run Finished $result;$null=Complete-GcuEvidenceRun $run $result
    $finished=(Evidence-Records $run)[0].value
    $completion=(Get-Content -LiteralPath (Join-Path $run.path 'completion.json') -Raw|ConvertFrom-Json).value
    foreach($value in @($finished,$completion)){
        $failure=$value.sessionError
        if($null -eq $failure){throw 'sessionError is missing'}
        Assert ((($failure.PSObject.Properties.Name|Sort-Object) -join ',') -ceq 'category,exceptionType,lineNumber,scriptFile,stage')
        Assert ($failure.stage -ceq 'receive' -and $failure.category -ceq 'receive_failed')
        Assert ($failure.exceptionType -ceq 'System.IO.IOException' -and $failure.scriptFile -ceq 'Read.ps1' -and $failure.lineNumber -eq 23)
        Assert ($value.status -ceq 'failed' -and $value.recovery -ceq 'unconfirmed' -and $value.errors[0] -ceq 'observe:Restored')
    }
    foreach($file in Get-ChildItem -LiteralPath $run.path -File){
        Assert (-not [Text.Encoding]::UTF8.GetString([IO.File]::ReadAllBytes($file.FullName)).Contains('NEVER_SAVE_THIS'))
    }
}
Check 'Finished and completion record null for absent or empty session error' {
    foreach($explicitNull in @($false,$true)){
        $run=New-GcuEvidenceRun ([Guid]::NewGuid());$result=Evidence-Result
        if($explicitNull){$result|Add-Member sessionError $null}
        $null=Write-GcuRunEvidence $run Finished $result;$null=Complete-GcuEvidenceRun $run $result
        $finished=(Evidence-Records $run)[0].value
        $completion=(Get-Content -LiteralPath (Join-Path $run.path 'completion.json') -Raw|ConvertFrom-Json).value
        foreach($value in @($finished,$completion)){
            if($null -eq $value.PSObject.Properties['sessionError']){throw 'sessionError property is missing'}
            Assert ($null -eq $value.sessionError)
        }
    }
}
Check 'nested values in safe session error fields fail the existing scalar boundary' {
    $run=New-GcuEvidenceRun ([Guid]::NewGuid());$result=Evidence-Result
    $result|Add-Member sessionError @{stage=@{password='NEVER_SAVE_THIS'};category='receive_failed';exceptionType='System.IO.IOException';scriptFile='Read.ps1';lineNumber=23}
    Assert-Rejected {Write-GcuRunEvidence $run Finished $result}
    Assert-Rejected {Complete-GcuEvidenceRun $run $result}
    Assert ((Evidence-Records $run).Count -eq 0)
    Assert (-not [IO.File]::Exists((Join-Path $run.path 'completion.json')))
}
Write-Output ('Evidence test artifacts: '+$testRoot)
Finish-Tests
