#Requires -Version 7.5
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../gcu-pl1-control/TestSupport.ps1')
$entry = Join-Path $PSScriptRoot 'Invoke-Priority60.ps1'
$testDirectory = Join-Path $PSScriptRoot ('../../.test-data/priority-' + [Guid]::NewGuid().ToString('N'))
$testDirectory = [IO.Path]::GetFullPath($testDirectory)

foreach ($version in 'control','diagnostic') {
    . (Join-Path $PSScriptRoot 'PriorityPackage.ps1') -Variant $version
    . (Join-Path $script:controlTools 'CpuWork.ps1')
    $other = if ($version -eq 'control') { 'diagnostic' } else { 'control' }
    $otherIds = (Get-Content -LiteralPath $script:pairIdsPath -Raw | ConvertFrom-Json).$other
    $sealed = $script:priorityDirectory
    $root = Join-Path $testDirectory $version
    Assert-GcuEvidencePath $root
    $script:GcuCpuPackageRoot = Join-Path $root 'packages'
    $script:GcuEvidenceResults = Join-Path $root 'results'
    $script:GcuFull60BaselinePath = Join-Path $root 'baseline.json'
    $script:priorityDirectory = Join-Path $root 'runtime'
    [void][IO.Directory]::CreateDirectory($script:priorityDirectory)
    Get-ChildItem -LiteralPath $sealed -File | Copy-Item -Destination $script:priorityDirectory
    $program = Get-GcuCpuCalibrationPath
    $originalInputs = @(Get-GcuHistoryPackageFiles)
    # Only the four fixture files vary in these tests. The two real candidates get a separate full verification.
    function Get-GcuCpuPackageFiles {
        param([switch]$FullMeasurement)
        Assert $FullMeasurement
        $directory = Split-Path -Parent (Get-GcuCpuCalibrationPath)
        foreach ($item in Get-ChildItem -LiteralPath $directory -File | Sort-Object Name) {
            [pscustomobject]@{path=[IO.Path]::GetRelativePath($script:GcuEvidenceWorkspace,$item.FullName);sha256=(Get-FileHash -LiteralPath $item.FullName).Hash}
        }
    }
    $base = New-GcuCpuPackage -PackageId $script:priorityIds.baseline -FullMeasurement -Gaming60
    $candidate = New-GcuCpuPackage -PackageId $script:priorityIds.candidate -FullMeasurement -Gaming60
    Write-Priority60Json $script:GcuFull60BaselinePath @{schemaVersion=1;packageId=$base.packageId;sha256=$base.sha256}
    $PackageId = [Guid]$candidate.packageId
    $ExpectedSha256 = $candidate.sha256
    . (Join-Path $script:controlTools 'Start-GcuFullCpuMeasurement.ps1') -PackageId $PackageId -ExpectedSha256 $ExpectedSha256 -AppliedPl1 60
    Check "$version history and foreground select the same program" {
        Assert ($PackageId.ToString('D') -ceq $candidate.packageId -and $ExpectedSha256 -ceq $candidate.sha256)
        $receipt = Test-Priority60Candidate $PackageId $ExpectedSha256
        Assert ($receipt.variant -ceq $version -and $receipt.baselinePackageId -ceq $base.packageId)
        Assert ($receipt.calibration -ceq [IO.Path]::GetRelativePath($script:GcuEvidenceWorkspace,$program))
        Assert (@($originalInputs | Where-Object { $_.path -ceq $receipt.calibration -and $_.sha256 -ceq $receipt.calibrationSha256 }).Count -eq 1)
        Assert (@($originalInputs | Where-Object { $_.path -like '.build\pf\bin\CpuCalibration\*' }).Count -eq 0)
    }
    Check "$version foreground handoff preserves the verified identity and rejects mistyped fields" {
        $receiptPath = Join-Path $root 'verification.json'
        $handoff = Invoke-GcuFullCpuLaunch $PackageId $ExpectedSha256 60 -Verify {
            param($id,$hash)
            $receipt = Test-Priority60Candidate $id $hash
            $receipt | Add-Member -NotePropertyName atUtc -NotePropertyValue ([DateTimeOffset]::UtcNow.ToString('O'))
            Write-Priority60Json $receiptPath $receipt
            return $receipt
        } -Cancelled { $false } -Elevate {
            param($id,$hash)
            [pscustomobject]@{id=$id;hash=$hash;variant=$script:priorityVariant}
        }
        Assert ($handoff.id -eq $PackageId -and $handoff.hash -ceq $ExpectedSha256 -and $handoff.variant -ceq $version)
        $current = Test-Priority60Candidate $handoff.id $handoff.hash
        $verified = Get-Content -LiteralPath $receiptPath -Raw | ConvertFrom-Json -DateKind String
        Assert-Priority60Receipt $current $verified
        $verified.applyPl1 = '60'
        Assert-Rejected { Assert-Priority60Receipt $current $verified }
        $verified.applyPl1 = 60
        $verified.executed = 0
        Assert-Rejected { Assert-Priority60Receipt $current $verified }
        $verified.executed = $false
        $verified.variant = $other
        Assert-Rejected { Assert-Priority60Receipt $current $verified }
    }
    Check "$version rejects other candidate, baseline as candidate and wrong hash" {
        Assert-Rejected { Test-Priority60Candidate $otherIds.candidate $candidate.sha256 }
        Assert-Rejected { Test-Priority60Candidate $base.packageId $base.sha256 }
        Assert-Rejected { Test-Priority60Candidate $PackageId ('0'*64) }
        Assert-Rejected { & $entry -Variant $other -PackageId $PackageId -ExpectedSha256 $ExpectedSha256 }
    }
    Check "$version rejects another version's pointer even with a valid matching file list" {
        $foreign = New-GcuCpuPackage -PackageId $otherIds.baseline -FullMeasurement -Gaming60
        $oldPointer = $script:GcuFull60BaselinePath
        $script:GcuFull60BaselinePath = Join-Path $root 'wrong-pointer.json'
        try {
            Write-Priority60Json $script:GcuFull60BaselinePath @{schemaVersion=1;packageId=$foreign.packageId;sha256=$foreign.sha256}
            Assert-Rejected { Test-Priority60Candidate $PackageId $ExpectedSha256 }
        } finally { $script:GcuFull60BaselinePath = $oldPointer }
    }
    Check "$version rejects swapped and production DLLs before history or execution" {
        $state = @{calls=0}
        foreach ($source in ".build/pri60/pair-20261212/$other", '.build/pf/bin/CpuCalibration/Release/net10.0') {
            $file = Join-Path $script:GcuEvidenceWorkspace "$source/CpuCalibration.dll"
            try {
                [IO.File]::Copy($file,$program,$true)
                Assert-Rejected { Test-Priority60Candidate $PackageId $ExpectedSha256 }
                Assert-Rejected { Invoke-GcuPreparedCpuPackage $PackageId $ExpectedSha256 -FullMeasurement -Gaming60 `
                    -CheckHistory { $state.calls++ } -Execute { $state.calls++ } }
                Assert ($state.calls -eq 0 -and !(Test-Path -LiteralPath (Join-Path (Split-Path $candidate.path) 'launch.once')))
            } finally { [IO.File]::Copy((Join-Path $sealed 'CpuCalibration.dll'),$program,$true) }
        }
    }
    Check "$version rejects modified dependency and additional runtime files" {
        $core = Join-Path $script:priorityDirectory 'PerformanceTuner.Core.dll'
        try {
            [IO.File]::AppendAllText($core,'fixture')
            Assert-Rejected { Test-Priority60Candidate $PackageId $ExpectedSha256 }
        } finally { [IO.File]::Copy((Join-Path $sealed 'PerformanceTuner.Core.dll'),$core,$true) }
        $extra = Join-Path $script:priorityDirectory 'extra.dll'
        [IO.File]::WriteAllText($extra,'fixture')
        try { Assert-Rejected { Test-Priority60Candidate $PackageId $ExpectedSha256 } }
        finally { Remove-Item -LiteralPath $extra }
    }
    Check "$version pre-launch cancellation and history refusal leave no claim" {
        $state = @{calls=0}
        $result = Invoke-GcuFullCpuLaunch $PackageId $ExpectedSha256 60 -Verify {param($id,$hash) Test-Priority60Candidate $id $hash} `
            -Cancelled {$true} -Elevate {$state.calls++}
        Assert ($null -eq $result -and $state.calls -eq 0)
        Assert-Rejected { Invoke-GcuPreparedCpuPackage $PackageId $ExpectedSha256 -FullMeasurement -Gaming60 `
            -CheckHistory { throw 'fixture history blocked' } -Execute { $state.calls++ } }
        Assert ($state.calls -eq 0 -and !(Test-Path -LiteralPath (Join-Path (Split-Path $candidate.path) 'launch.once')))
    }
    Check "$version worker creation and result reader use the selected DLL, consumed package is rejected" {
        $state = @{calls=0}
        $reply = Invoke-GcuPreparedCpuPackage $PackageId $ExpectedSha256 -FullMeasurement -Gaming60 -CheckHistory { $state.calls++ } -Execute {
            param($pkg,$digest)
            $run = New-GcuEvidenceRun -RunId $pkg.packageId
            $applied = Join-Path $run.path '000003-Applied.json'
            Write-Priority60Json $applied @{fixture=$true}
            $worker = New-GcuCpuWorker -Run $run -Executable (Get-GcuCpuCalibrationPath) -PackageSha256 $digest `
                -AppliedPath $applied -InputKind offline_simulation -FullMeasurement -Gaming60
            Assert ($worker.executable -ceq $program -and $worker.request.packageSha256 -ceq $ExpectedSha256)
            Assert ($worker.captureFlag -ceq '--capture-gcu-full-cpu' -and $null -eq $worker.process -and $null -eq $worker.stopEvent)
            function Read-GcuCpuWorkerResult { param($Path,$Request,$RequestSha256,$Executable) return $Executable }
            $worker.process = [pscustomobject]@{HasExited=$true}
            $worker.process | Add-Member ScriptMethod WaitForExit {}
            Assert ((& $worker.ReadResult $worker) -ceq $program)
            $state.calls++
            @{status='failed';path=$run.path}
        }
        Assert ($reply.status -ceq 'failed' -and $state.calls -eq 2)
        Assert-Rejected { Test-Priority60Candidate $PackageId $ExpectedSha256 }
    }
}
Finish-Tests
