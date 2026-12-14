#Requires -Version 7.5
[CmdletBinding(DefaultParameterSetName='Verify')]
param(
    [Parameter(Mandatory)][ValidateSet('diagnostic',IgnoreCase=$false)][string]$Variant,
    [Parameter(Mandatory)][Guid]$PackageId,
    [Parameter(Mandatory)][ValidatePattern('\A[0-9A-Fa-f]{64}\z')][string]$ExpectedSha256,
    [Parameter(Mandatory,ParameterSetName='Start')][switch]$Start,
    [Parameter(Mandatory,ParameterSetName='Run')][switch]$RunPrepared
)

$ErrorActionPreference = 'Stop'
$operation = $PSCmdlet.ParameterSetName
. (Join-Path $PSScriptRoot 'PriorityPackage.ps1') -Variant $Variant
if ($PackageId.ToString('D') -cne $script:priorityIds.candidate) { throw 'Wrong priority candidate.' }
Assert-Priority60Unused $script:priorityIds.baseline
$launchRoot = Get-Priority60LaunchDirectory $PackageId
if ($operation -ne 'Run') { Assert-Priority60Unused $PackageId }
if ($operation -eq 'Verify') {
    Test-Priority60Candidate $PackageId $ExpectedSha256 | ConvertTo-Json -Depth 5
    exit 0
}

Assert-HighestRecorderReady $ExpectedSha256
$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole(
    [Security.Principal.WindowsBuiltInRole]::Administrator)
if ($RunPrepared) {
    if (!$admin) { throw 'Expected elevation from the verified foreground wrapper.' }
    $receiptPath = Join-Path $launchRoot 'verification.json'
    Assert-GcuEvidencePath $receiptPath
    $verified = Get-Content -LiteralPath $receiptPath -Raw | ConvertFrom-Json -DateKind String
    Set-Priority60Environment (Join-Path $launchRoot 'worker-env')
    $current = Test-Priority60Candidate $PackageId $ExpectedSha256
    Assert-Priority60Receipt $current $verified
    if (Test-Path -LiteralPath (Join-Path $launchRoot 'cancel.request')) { exit 1 }
    foreach ($stream in 'stdout','stderr') {
        $name = if ($stream -eq 'stdout') { 'run.stdout.json' } else { 'run.stderr.txt' }
        $file = [IO.File]::Open((Join-Path $launchRoot $name),[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::Read)
        $writer = [IO.StreamWriter]::new($file,[Text.UTF8Encoding]::new($false))
        $writer.AutoFlush = $true
        if ($stream -eq 'stdout') { [Console]::SetOut($writer) } else { [Console]::SetError($writer) }
    }
    $reply = Invoke-GcuPreparedCpuPackage -PackageId $PackageId -ExpectedSha256 $ExpectedSha256 -FullMeasurement -Gaming60 `
        -CheckHistory {
            Test-GcuCpuHistory
            Assert-HighestRecorderReady $ExpectedSha256
            if (Test-Path -LiteralPath (Join-Path $launchRoot 'cancel.request')) { throw 'Cancelled before launch.' }
        } -Execute { param($package,$hash) Invoke-GcuNativeCpuPackage $package $hash }
    [Console]::Out.WriteLine(($reply | ConvertTo-Json -Depth 8))
    if ($reply.status -ceq 'diagnostic_completed') { exit 0 }
    exit 1
}
if (!$Start -or $admin) { throw 'Use an ordinary foreground session for the approved candidate.' }

. (Join-Path $script:controlTools 'Start-GcuFullCpuMeasurement.ps1') -PackageId $PackageId -ExpectedSha256 $ExpectedSha256 -AppliedPl1 60
$entry = $PSCommandPath
$identity = @{packageId=$PackageId.ToString('D');sha256=$ExpectedSha256.ToUpperInvariant();applyPl1=60;
              measurementKind='cpu_gaming60_4w3s_v1';variant=$Variant}
Set-Priority60Environment (Join-Path $launchRoot 'foreground-env')
Write-Priority60Json (Join-Path $launchRoot 'launch-intent.json') ($identity + @{atUtc=[DateTimeOffset]::UtcNow.ToString('O')})
$process = $null
$code = 2
$nativeCode = $null
$state = 'launch_unconfirmed'
$cancelError = $false
try {
    $process = Invoke-GcuFullCpuLaunch $PackageId $ExpectedSha256 60 -Verify {
        param($id,$hash)
        $receipt = Test-Priority60Candidate $id $hash
        $receipt | Add-Member -NotePropertyName atUtc -NotePropertyValue ([DateTimeOffset]::UtcNow.ToString('O'))
        Write-Priority60Json (Join-Path $launchRoot 'verification.json') $receipt
        return $receipt
    } -Cancelled { Test-Path -LiteralPath (Join-Path $launchRoot 'cancel.request') } -Elevate {
        param($id,$hash)
        Assert-HighestRecorderReady $hash
        Start-Process -FilePath 'C:\Program Files\PowerShell\7\pwsh.exe' -Verb RunAs -WindowStyle Hidden `
            -WorkingDirectory $script:GcuEvidenceWorkspace -PassThru -ArgumentList @('-NoProfile','-NonInteractive','-File',
            ('"'+$entry+'"'),'-RunPrepared','-Variant',$script:priorityVariant,'-PackageId',$id.ToString('D'),'-ExpectedSha256',$hash)
    }
    if ($null -eq $process) { $state='cancelled_before_elevation'; $code=1 }
    else {
        $runPath = Join-Path $script:GcuEvidenceResults $PackageId.ToString('N')
        $sent = $false
        while (!$process.HasExited) {
            try {
                if (!$sent -and (Test-Path -LiteralPath (Join-Path $launchRoot 'cancel.request')) -and
                        (Test-Path -LiteralPath (Join-Path $runPath 'started.once'))) {
                    $sent = $true
                    $cancelPath = Join-Path $runPath 'cancel.request'
                    if (!(Test-Path -LiteralPath $cancelPath)) { Write-GcuEvidenceFile $cancelPath ([Text.Encoding]::UTF8.GetBytes('cancel')) }
                }
            } catch { $cancelError = $true }
            Start-Sleep -Milliseconds 100
            $process.Refresh()
        }
        $nativeCode = $process.ExitCode
        $code = if ($cancelError) { 2 } else { $nativeCode }
        $state = 'exited'
    }
} finally {
    if ($null -ne $process) {
        try { $process.WaitForExit(); $nativeCode=$process.ExitCode } finally { $process.Dispose() }
    }
    Write-Priority60Json (Join-Path $launchRoot 'exit.json') ($identity + @{status=$state;exitCode=$code;
        nativeExitCode=$nativeCode;cancellationForwardingFailed=$cancelError;atUtc=[DateTimeOffset]::UtcNow.ToString('O')})
}
exit $code
