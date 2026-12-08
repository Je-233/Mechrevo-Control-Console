. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'ProfileSnapshot.ps1')
. (Join-Path $PSScriptRoot 'RecoveryEvidence.ps1')
$script:GcuRecoveryChecks=Join-Path $PSScriptRoot ('evidence/recovery-evidence-'+[Guid]::NewGuid().ToString('N'))
$source=[pscustomobject]@{runId='6eba6d12-7037-4f37-b131-64d72b4d8ccc';baselinePl1=80;appliedPl1=75;files=@(@{path='old-evidence.json';sha256='A'*64})}

Check 'new check binds source and rejects duplicate without overwriting' {
    $id=[Guid]::NewGuid();$check=New-GcuRecoveryCheck $id $source
    $original=[IO.File]::ReadAllBytes((Join-Path $check.path 'source.json'))
    Assert-Rejected {New-GcuRecoveryCheck $id $source}
    $saved=Get-Content -LiteralPath (Join-Path $check.path 'source.json') -Raw|ConvertFrom-Json
    Assert ($saved.checkId -ceq $id.ToString('D') -and $saved.sourceRunId -ceq $source.runId)
    Assert ($saved.schemaVersion -eq 2 -and $saved.appliedPl1 -eq 75 -and $saved.baselinePl1 -eq 80)
    Assert ($saved.files.Count -eq 1 -and $saved.files[0].sha256 -ceq ('A'*64))
    Assert ([Convert]::ToHexString($original) -ceq [Convert]::ToHexString([IO.File]::ReadAllBytes((Join-Path $check.path 'source.json'))))
}
Check 'current snapshot preserves original bytes and reuses them in completion' {
    $check=New-GcuRecoveryCheck ([Guid]::NewGuid()) $source
    $snapshot=Snapshot 80
    $observation=@{valid=$true;snapshot=$snapshot;firmware=@(80,80,165);observedStates=@();secret='never-save'}
    Write-GcuRecoveryEvidence $check Current $observation
    $result=@{inputKind='offline_simulation';status='simulated_completed';FormalEligible=$false;observations=@{Current=$observation};errors=@();secret='never-save'}
    Write-GcuRecoveryEvidence $check Finished $result -Completion
    $saved=Get-Content -LiteralPath (Join-Path $check.path 'completion.json') -Raw
    $projection=($saved|ConvertFrom-Json).value.observations.Current.snapshot
    Assert ([Convert]::ToHexString([IO.File]::ReadAllBytes((Join-Path $check.path $projection.profileFile))) -ceq [Convert]::ToHexString($snapshot.profileBytes))
    Assert ([Convert]::ToHexString([IO.File]::ReadAllBytes((Join-Path $check.path $projection.mainOptionFile))) -ceq [Convert]::ToHexString($snapshot.mainOptionBytes))
    Assert (@(Get-ChildItem -LiteralPath $check.path -File -Filter '*.bin').Count -eq 2)
    Assert ($saved -notmatch 'never-save')
    Assert-Rejected {Write-GcuRecoveryEvidence $check Finished $result -Completion}
}
foreach($case in @(@{name='true';expected=$true},@{name='false';expected=$false},@{name='unknown';expected=$null})){
    Check ('firmware close projection preserves '+$case.name+' independently from transport close') {
        $check=New-GcuRecoveryCheck ([Guid]::NewGuid()) $source
        $observation=@{valid=($case.expected -eq $true);snapshot=(Snapshot 80);firmware=@(80,80,165);observedStates=@()}
        if($null -ne $case.expected){$observation.firmwareClosed=$case.expected}
        foreach($stage in @('Current','Restored')){Write-GcuRecoveryEvidence $check $stage $observation}
        $result=@{closed=$true;errors=@();observations=@{Current=$observation;Restored=$observation}}
        Write-GcuRecoveryEvidence $check Finished $result
        Write-GcuRecoveryEvidence $check Finished $result -Completion
        foreach($stage in @('Current','Restored')){
            $file=Get-ChildItem -LiteralPath $check.path -File -Filter ('*-'+$stage+'.json')
            $saved=Get-Content -LiteralPath $file.FullName -Raw|ConvertFrom-Json
            Assert ($saved.value.PSObject.Properties.Name -contains 'firmwareClosed')
            Assert ([object]::Equals($saved.value.firmwareClosed,$case.expected))
        }
        foreach($file in @('000003-Finished.json','completion.json')){
            $saved=Get-Content -LiteralPath (Join-Path $check.path $file) -Raw|ConvertFrom-Json
            Assert $saved.value.closed
            foreach($stage in @('Current','Restored')){
                $projected=$saved.value.observations.$stage
                Assert ($projected.PSObject.Properties.Name -contains 'firmwareClosed')
                Assert ([object]::Equals($projected.firmwareClosed,$case.expected))
            }
        }
    }.GetNewClosure()
}
Check 'snapshot digest mismatch prevents stage and raw byte writes' {
    $check=New-GcuRecoveryCheck ([Guid]::NewGuid()) $source
    $snapshot=Snapshot 80;$snapshot.profileBytes[0]=32
    Assert-Rejected {Write-GcuRecoveryEvidence $check Current @{snapshot=$snapshot;firmware=@();observedStates=@()}}
    Assert (@(Get-ChildItem -LiteralPath $check.path -File -Filter '*.bin').Count -eq 0)
}
Check 'safe errors omit exception message credentials and additional object fields' {
    $check=New-GcuRecoveryCheck ([Guid]::NewGuid()) $source
    $failure=@{stage='receive';category='receive_failed';exceptionType='System.IO.IOException';scriptFile='mock.ps1';lineNumber=17;message='never-save';password='never-save'}
    Write-GcuRecoveryEvidence $check Finished @{errors=@($failure);observations=@{}} -Completion
    $saved=Get-Content -LiteralPath (Join-Path $check.path 'completion.json') -Raw
    $errorInfo=($saved|ConvertFrom-Json).value.errors[0]
    Assert ($errorInfo.scriptFile -ceq 'mock.ps1' -and $errorInfo.lineNumber -eq 17)
    Assert ($errorInfo.PSObject.Properties.Name.Count -eq 5 -and $saved -notmatch 'never-save')
}
Check 'cancel marker is scoped to its check and remains recorded' {
    $first=New-GcuRecoveryCheck ([Guid]::NewGuid()) $source
    $second=New-GcuRecoveryCheck ([Guid]::NewGuid()) $source
    [IO.File]::WriteAllBytes((Join-Path $first.path 'cancel.request'),[byte[]]@())
    Assert (Test-GcuRecoveryCancellation $first)
    Assert $first.cancelled
    Assert (-not (Test-GcuRecoveryCancellation $second))
}
Finish-Tests
