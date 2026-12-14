#Requires -Version 7.5
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../gcu-pl1-control/TestSupport.ps1')
. (Join-Path $PSScriptRoot 'PriorityPackage.ps1') -Variant diagnostic
$entry = Join-Path $PSScriptRoot 'Invoke-Priority60.ps1'
$realRoot = $script:GcuEvidenceWorkspace
$sealed = $script:priorityDirectory
$testRoot = Join-Path $realRoot ('.test-data/highest-' + [Guid]::NewGuid().ToString('N'))
Assert-GcuEvidencePath $testRoot
$fixture = Join-Path $testRoot 'runtime'
[void][IO.Directory]::CreateDirectory($fixture)
Get-ChildItem -LiteralPath $sealed -File | Copy-Item -Destination $fixture
$fileHash = (Get-FileHash -LiteralPath (Get-GcuCpuCalibrationPath)).Hash
$prior = Get-Content -LiteralPath (Join-Path $realRoot 'outputs/cpu-priority/pair-20261212/ids.json') -Raw | ConvertFrom-Json

Check 'solo package selects the sealed diagnostic build and new entry scripts' {
    $inputs = @(Get-GcuHistoryPackageFiles)
    $program = Get-GcuCpuCalibrationPath
    Assert ($program -ceq (Join-Path $realRoot '.build/pri60/pair-20261212/diagnostic/CpuCalibration.dll'))
    foreach ($path in $entry, (Join-Path $PSScriptRoot 'PriorityPackage.ps1'), $script:soloIdsPath, $program) {
        $relative = [IO.Path]::GetRelativePath($realRoot,$path)
        $match = @($inputs | Where-Object { $_.path -ceq $relative })
        Assert ($match.Count -eq 1 -and $match[0].sha256 -ceq (Get-FileHash -LiteralPath $path).Hash)
    }
    Assert (@($inputs | Where-Object { $_.path -like '.tools\cpu-priority-diagnostic\*' }).Count -eq 0)
}
Check 'rejects both former candidates, the new baseline and the ordinary variant' {
    foreach ($id in $prior.control.candidate, $prior.diagnostic.candidate, $script:priorityIds.baseline) {
        Assert-Rejected { Test-Priority60Candidate $id $fileHash }
        Assert-Rejected { & $entry -Variant diagnostic -PackageId $id -ExpectedSha256 $fileHash }
    }
    Assert-Rejected { & $entry -Variant control -PackageId $script:priorityIds.candidate -ExpectedSha256 $fileHash }
}
Check 'ordinary program substituted for Highest is refused' {
    $script:priorityDirectory = $fixture
    try {
        $target = Get-GcuCpuCalibrationPath
        [IO.File]::Copy((Join-Path $realRoot '.build/pri60/pair-20261212/control/CpuCalibration.dll'),$target,$true)
        Assert-Rejected { Get-GcuCpuCalibrationPath }
    } finally { $script:priorityDirectory = $sealed }
}

# Keep all simulated recorder receipts away from the real plan and package directories.
$script:GcuEvidenceWorkspace = $testRoot
$folder = Join-Path $testRoot ('.tools/wd/' + ([guid]$script:priorityIds.diagnosticId).ToString('N'))
[void][IO.Directory]::CreateDirectory((Join-Path $folder 'output'))
$fakeHash = 'A' * 64
$binding = @{runId=$script:priorityIds.candidate;diagnosticId=$script:priorityIds.diagnosticId;
             wprInstance='WD_' + ([guid]$script:priorityIds.diagnosticId).ToString('N')}
$request = $binding + @{variant='diagnostic';packageSha256=$fakeHash}
$clock = Join-Path $folder 'output/session-clocks.stdout.txt'
Write-Priority60Json $clock @{fixture=$true}
Write-Priority60Json (Join-Path $folder 'plan.json') ($request + @{purpose='standalone_highest_60w'})
$expected = (Get-FileHash -LiteralPath (Join-Path $folder 'plan.json')).Hash
$approvalPath = Join-Path $folder 'authorization.json'
$approval = $request + @{planSha256=$expected;approvalByUser=$true;conditionsConfirmed=$true;purpose='standalone_highest_60w'}
Write-Priority60Json $approvalPath $approval
Write-Priority60Json (Join-Path $folder 'intent.json') ($request + @{planSha256=$expected})
Write-Priority60Json (Join-Path $folder 'ready.json') ($binding + @{planSha256=$expected;clocksSha256=(Get-FileHash -LiteralPath $clock).Hash})
Check 'a ready file alone cannot replace the recorder start marker' {
    Assert-Rejected { Assert-HighestRecorderReady $fakeHash }
}
[IO.File]::WriteAllText((Join-Path $folder 'recorder.once'),'fixture')
Check 'active recorder matches the new package only' {
    Assert-HighestRecorderReady $fakeHash
    Assert-Rejected { Assert-HighestRecorderReady ('B'*64) }
}
Check 'an old approval or explicit refusal blocks the handoff' {
    try {
        foreach ($bad in @(@{runId=$prior.diagnostic.candidate},@{approvalByUser=$false},@{approvalByUser='true'})) {
            $record = $approval.Clone()
            foreach ($key in $bad.Keys) { $record[$key]=$bad[$key] }
            [IO.File]::WriteAllText($approvalPath,($record | ConvertTo-Json))
            Assert-Rejected { Assert-HighestRecorderReady $fakeHash }
        }
    } finally { [IO.File]::WriteAllText($approvalPath,($approval | ConvertTo-Json)) }
}
Check 'cancel, trace stop and previous closeout each prevent handoff' {
    Assert-HighestRecorderReady $fakeHash
    foreach ($name in 'cancel.request','stop.request','stopping.json','recorder.json','closeout.json') {
        $flag = Join-Path $folder $name
        [IO.File]::WriteAllText($flag,'fixture')
        try { Assert-Rejected { Assert-HighestRecorderReady $fakeHash } }
        finally { Remove-Item -LiteralPath $flag }
    }
}
Check 'a changed clock receipt prevents handoff' {
    [IO.File]::AppendAllText($clock,' ')
    Assert-Rejected { Assert-HighestRecorderReady $fakeHash }
}
Finish-Tests
