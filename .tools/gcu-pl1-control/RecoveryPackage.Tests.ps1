. (Join-Path $PSScriptRoot 'TestSupport.ps1')
$module=Join-Path $PSScriptRoot 'RecoveryPackage.ps1'
if(Test-Path -LiteralPath $module){. $module}
$script:packageTestRoot=Join-Path $PSScriptRoot ('evidence/recovery-package-'+[Guid]::NewGuid().ToString('N'))
$script:GcuRecoveryPackageRoot=Join-Path $script:packageTestRoot 'packages'
$script:packageSource=[pscustomobject]@{PSTypeName='Gcu.VerifiedRecoverySource';runId='6eba6d12-7037-4f37-b131-64d72b4d8ccc';identity='fixed-old-identity';baselinePl1=80;appliedPl1=75;files=@(@{path='synthetic-old-evidence.json';sha256='A'*64})}
$script:packageSource077=[pscustomobject]@{PSTypeName='Gcu.VerifiedRecoverySource';runId='077ce1b9-3a45-41c6-ab57-8522815742b7';identity='fixed-077-identity';baselinePl1=80;appliedPl1=75;files=@(@{path='synthetic-077-evidence.json';sha256='C'*64})}
function Read-GcuRecoverySource([string]$SourceRunId='6eba6d12-7037-4f37-b131-64d72b4d8ccc') {
    if($SourceRunId -ceq $script:packageSource.runId){return $script:packageSource}
    if($SourceRunId -ceq $script:packageSource077.runId){return $script:packageSource077}
    throw 'Unknown fixed source.'
}
$entry=Join-Path $PSScriptRoot 'Invoke-GcuIndependentRecovery.ps1'
function New-TestPackage {New-GcuRecoveryPackage -CheckId ([Guid]::NewGuid())}
function Invoke-TestPackage($Prepared,[scriptblock]$Execute){Invoke-GcuPreparedRecovery -CheckId $Prepared.checkId -ExpectedSha256 $Prepared.sha256 -Execute $Execute}
function Change-Manifest($Prepared,[scriptblock]$Change){
    $manifest=Get-Content -LiteralPath $Prepared.path -Raw|ConvertFrom-Json -Depth 20
    & $Change $manifest
    [IO.File]::WriteAllText($Prepared.path,($manifest|ConvertTo-Json -Depth 20))
    $Prepared.sha256=(Get-FileHash -LiteralPath $Prepared.path).Hash
}
Check 'default CLI works alone without loading source or native boundaries' {
    $dir=Join-Path $script:packageTestRoot 'help-only';[void][IO.Directory]::CreateDirectory($dir)
    Copy-Item -LiteralPath $entry -Destination (Join-Path $dir 'entry.ps1')
    $text=& (Join-Path $PSHOME 'pwsh.exe') -NoProfile -NonInteractive -File (Join-Path $dir 'entry.ps1') 2>&1
    Assert ($LASTEXITCODE -eq 0 -and ($text -join '') -match 'Prepare')
    Assert (@(Get-ChildItem -LiteralPath $dir -Force).Count -eq 1)
}
Check 'prepare binds inputs and runtime without consuming launch' {
    $p=New-TestPackage;$manifest=Get-Content -LiteralPath $p.path -Raw|ConvertFrom-Json
    Assert ($p.status -ceq 'prepared' -and -not $p.executed)
    Assert ($manifest.kind -ceq 'independent_recovery' -and $manifest.sourceRunId -ceq $script:packageSource.runId)
    Assert ($manifest.schemaVersion -eq 2 -and $manifest.appliedPl1 -eq 75)
    Assert ($manifest.sourceIdentity -ceq 'fixed-old-identity' -and $manifest.files.Count -gt 15)
    Assert ($manifest.scope.maxGetStatus -eq 4 -and $manifest.scope.maxRestoreRequests -eq 1 -and $manifest.scope.applyRequests -eq 0)
    Assert ($manifest.runtime.processArchitecture -ceq 'X64')
    Assert (-not (Test-Path -LiteralPath (Join-Path (Split-Path $p.path) 'launch.once')))
    Assert-Rejected {New-GcuRecoveryPackage -CheckId $p.checkId}
    Assert ((Get-FileHash -LiteralPath $p.path).Hash -ceq $p.sha256)
}
Check 'wrong digest rejects before execution or launch consumption' {
    $p=New-TestPackage;$p.sha256='0'*64;$script:launchCalls=0
    Assert-Rejected {Invoke-TestPackage $p {$script:launchCalls++}}
    Assert ($script:launchCalls -eq 0 -and -not (Test-Path -LiteralPath (Join-Path (Split-Path $p.path) 'launch.once')))
}
foreach($mutation in @('kind','identity','runtime','files','scope','checkId','unknown_source','other_source','power','missing_power')){
    Check "changed manifest $mutation rejects with updated digest" {
        $p=New-TestPackage;$script:launchCalls=0
        Change-Manifest $p {param($m)
            switch($mutation){
                kind {$m.kind='ordinary_run'}
                identity {$m.sourceIdentity='different-instance'}
                runtime {$m.runtime.powershellVersion='0.0'}
                files {$m.files=@($m.files|Select-Object -Skip 1)}
                scope {$m.scope.applyRequests=1}
                checkId {$m.checkId=[Guid]::NewGuid().ToString('D')}
                unknown_source {$m.sourceRunId='aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'}
                other_source {$m.sourceRunId=$script:packageSource077.runId;$m.sourceIdentity=$script:packageSource077.identity}
                power {$m.appliedPl1=60}
                missing_power {$m.PSObject.Properties.Remove('appliedPl1')}
            }
        }
        Assert-Rejected {Invoke-TestPackage $p {$script:launchCalls++}}
        Assert ($script:launchCalls -eq 0 -and -not (Test-Path -LiteralPath (Join-Path (Split-Path $p.path) 'launch.once')))
    }.GetNewClosure()
}
Check 'source evidence change prevents launch' {
    $p=New-TestPackage;$script:launchCalls=0
    $script:packageSource.files[0].sha256='B'*64
    try {Assert-Rejected {Invoke-TestPackage $p {$script:launchCalls++}}}
    finally {$script:packageSource.files[0].sha256='A'*64}
    Assert ($script:launchCalls -eq 0 -and -not (Test-Path -LiteralPath (Join-Path (Split-Path $p.path) 'launch.once')))
}
Check 'execution gets verified source after consuming launch exactly once' {
    $p=New-TestPackage;$script:launchCalls=0
    $script:expectedLaunch=Join-Path (Split-Path $p.path) 'launch.once'
    $action={param($package,$source)
        Assert (Test-Path -LiteralPath $script:expectedLaunch)
        Assert ([object]::ReferenceEquals($source,$script:packageSource))
        $script:launchCalls++
        @{status='simulated_completed';path='isolated';password='never-save'}
    }
    $r=Invoke-TestPackage $p $action
    Assert ($r.status -ceq 'simulated_completed' -and $script:launchCalls -eq 1)
    Assert-Rejected {Invoke-TestPackage $p $action}
    Assert ($script:launchCalls -eq 1)
    $saved=Get-Content -LiteralPath (Join-Path (Split-Path $p.path) 'launch-completion.json') -Raw
    Assert ($saved -notmatch 'password|never-save')
}
Check 'failed launch retains safe error and cannot retry' {
    $p=New-TestPackage;$script:launchCalls=0
    $r=Invoke-TestPackage $p {$script:launchCalls++;throw 'never-save-secret'}
    Assert ($r.status -ceq 'launch_failed' -and $script:launchCalls -eq 1)
    $saved=Get-Content -LiteralPath (Join-Path (Split-Path $p.path) 'launch-completion.json') -Raw
    $failure=($saved|ConvertFrom-Json).error
    Assert ($failure.category -ceq 'launch_failed' -and $failure.lineNumber -gt 0)
    Assert ($saved -notmatch 'never-save-secret')
    Assert-Rejected {Invoke-TestPackage $p {$script:launchCalls++}}
    Assert ($script:launchCalls -eq 1)
}
Check 'missing recovery package rejects before injected execution' {
    $script:launchCalls=0
    Assert-Rejected {Invoke-GcuPreparedRecovery -CheckId ([Guid]::NewGuid()) -ExpectedSha256 ('0'*64) -Execute {$script:launchCalls++}}
    Assert ($script:launchCalls -eq 0)
}
Check '077 preparation and execution bind the selected source instead of the default' {
    $p=New-GcuRecoveryPackage -SourceRunId $script:packageSource077.runId
    $manifest=Get-Content -LiteralPath $p.path -Raw|ConvertFrom-Json
    Assert ($manifest.sourceRunId -ceq $script:packageSource077.runId)
    Assert ($manifest.files[-1].path -ceq 'synthetic-077-evidence.json')
    $r=Invoke-TestPackage $p {param($package,$source)
        Assert ($package.sourceRunId -ceq '077ce1b9-3a45-41c6-ab57-8522815742b7')
        Assert ([object]::ReferenceEquals($source,$script:packageSource077))
        @{status='simulated_completed';path='isolated'}
    }
    Assert ($r.status -ceq 'simulated_completed' -and $r.sourceRunId -ceq $script:packageSource077.runId)
}
Check 'unknown prepare source rejects without creating a package' {
    $id=[Guid]::NewGuid()
    Assert-Rejected {New-GcuRecoveryPackage -CheckId $id -SourceRunId 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'}
    Assert (-not (Test-Path -LiteralPath (Join-Path $script:GcuRecoveryPackageRoot $id.ToString('N'))))
}
Check 'prepared recovery does not accept a runtime source override' {
    $p=New-TestPackage;$script:launchCalls=0
    Assert-Rejected {Invoke-GcuPreparedRecovery -CheckId $p.checkId -ExpectedSha256 $p.sha256 -SourceRunId $script:packageSource077.runId -Execute {$script:launchCalls++}}
    Assert ($script:launchCalls -eq 0 -and -not (Test-Path -LiteralPath (Join-Path (Split-Path $p.path) 'launch.once')))
}
Check 'CLI rejects source selection with RunPrepared before loading any module' {
    $dir=Join-Path $script:packageTestRoot 'run-override';[void][IO.Directory]::CreateDirectory($dir)
    Copy-Item -LiteralPath $entry -Destination (Join-Path $dir 'entry.ps1')
    $text=& (Join-Path $PSHOME 'pwsh.exe') -NoProfile -NonInteractive -File (Join-Path $dir 'entry.ps1') -RunPrepared ([Guid]::NewGuid()) -ExpectedSha256 ('0'*64) -SourceRunId $script:packageSource077.runId 2>&1
    Assert ($LASTEXITCODE -ne 0)
    Assert (@(Get-ChildItem -LiteralPath $dir -Force).Count -eq 1)
}
Check 'legacy schema1 without power remains75 only' {
    $p=New-TestPackage
    Change-Manifest $p {param($m)$m.schemaVersion=1;$m.PSObject.Properties.Remove('appliedPl1')}
    $r=Invoke-TestPackage $p {param($package,$source)Assert ($source.appliedPl1 -eq 75);@{status='simulated_completed';path='isolated'}}
    Assert ($r.status -ceq 'simulated_completed')
    $script:packageSource.appliedPl1=60
    try {
        $p=New-TestPackage
        $manifest=Get-Content -LiteralPath $p.path -Raw|ConvertFrom-Json
        Assert ($manifest.appliedPl1 -eq 60)
        Change-Manifest $p {param($m)$m.schemaVersion=1;$m.PSObject.Properties.Remove('appliedPl1')}
        Assert-Rejected {Invoke-TestPackage $p {throw 'never'}}
        Assert (-not(Test-Path -LiteralPath (Join-Path (Split-Path $p.path) 'launch.once')))
    }finally{$script:packageSource.appliedPl1=75}
}
Finish-Tests
