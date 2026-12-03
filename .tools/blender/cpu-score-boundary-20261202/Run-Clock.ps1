#requires -Version 7.4
[CmdletBinding()]
param([Parameter(Mandatory)][string]$BlenderExe)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
if ([IO.Path]::GetPathRoot($PSScriptRoot) -ne 'D:\') { throw 'Invoke the script from the D: project path.' }
$python = Join-Path $PSScriptRoot '../../b52/5.2/python/bin/python.exe' -Resolve
$checker = Join-Path $PSScriptRoot 'check_clock.py' -Resolve
$binary = (Get-Item -LiteralPath $BlenderExe).FullName
$proof = [ordered]@{
    passed = $false; formalEligible = $false; collectorPid = $PID; clock = 'TimeProvider.System'
    before = $null; after = $null; checker = $checker; binary = $binary; checkerExitCode = $null
    checkerOutput = [Collections.Generic.List[string]]::new(); runDirectory = $null
    resultPath = $null; logPath = $null; evidence = $null; errors = [Collections.Generic.List[string]]::new()
}
# A checker that never announces a fresh directory can only have an unassigned parent record.
$destination = Join-Path $PSScriptRoot ('collector-unassigned-{0}.json' -f [guid]::NewGuid())
$oldTemp = $env:TEMP, $env:TMP, $env:TMPDIR
function Test-ClockSample($sample) {
    $null -ne $sample -and $sample.qpf -gt 0 -and $sample.qpf -eq $sample.timestampFrequency -and
        $sample.qpcBefore -le $sample.timestamp -and $sample.timestamp -le $sample.qpcAfter
}

try {
    $env:TEMP = $env:TMP = $env:TMPDIR = $PSScriptRoot
    Add-Type -TypeDefinition @'
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

public static class BlenderCollectorClockV1 {
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool QueryPerformanceFrequency(out long value);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool QueryPerformanceCounter(out long value);

    public static object Read() {
        var clock = TimeProvider.System;
        long timestampFrequency = clock.TimestampFrequency;
        if (!QueryPerformanceFrequency(out long qpf) || !QueryPerformanceCounter(out long qpcBefore))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        long timestamp = clock.GetTimestamp();
        if (!QueryPerformanceCounter(out long qpcAfter))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        return new { qpf, timestampFrequency, qpcBefore, timestamp, qpcAfter };
    }
}
'@
    $existing = @(Get-ChildItem -LiteralPath $PSScriptRoot -Directory -Name -Filter 'clock-run-*')
    $proof.before = [BlenderCollectorClockV1]::Read()
    if (!(Test-ClockSample $proof.before)) { throw 'Invalid initial TimeProvider/QPC bracket or frequency.' }
    try {
        & $python -E -s -B -X utf8 $checker --blender $binary 2>&1 | ForEach-Object { $proof.checkerOutput.Add([string]$_) }
        $proof.checkerExitCode = $LASTEXITCODE
    } catch {
        $proof.errors.Add($_.Exception.Message)
    } finally {
        try { $proof.after = [BlenderCollectorClockV1]::Read() } catch { $proof.errors.Add($_.Exception.Message) }
    }

    $announced = @($proof.checkerOutput -clike 'Diagnostic directory beside check_clock.py:*')
    if ($announced.Count -ne 1 -or $announced[0] -cnotmatch '^Diagnostic directory beside check_clock\.py: (clock-run-[a-z0-9_-]+)$') {
        throw 'Expected exactly one run directory announcement from this checker invocation.'
    }
    $name = $Matches[1]
    if ($name -in $existing) { throw 'The announced directory existed before this invocation.' }
    $run = Get-Item -LiteralPath (Join-Path $PSScriptRoot $name)
    if (!$run.PSIsContainer -or ($run.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Invalid run directory.' }
    $proof.runDirectory = $run.FullName
    $proof.resultPath = Join-Path $run.FullName 'result.json'
    $proof.logPath = Join-Path $run.FullName 'blender.log'
    $destination = Join-Path $run.FullName 'collector-clock.json'

    $child = Get-Content -LiteralPath $proof.resultPath -Raw -Encoding utf8 | ConvertFrom-Json -AsHashtable
    $render = $child.evidence.render
    $facts = [ordered]@{
        blenderPid = $child.pid; qpf = $render.qpf
        renderStartTicks = $render.before; renderEndTicks = $render.after
        scoreStartTicks = $child.evidence.scoreStartTicks; scoreEndTicks = $child.evidence.scoreEndTicks
    }
    $proof.evidence = $facts
    if ($proof.checkerExitCode -ne 0 -or $child.passed -isnot [bool] -or !$child.passed) {
        throw "Checker failed (exit $($proof.checkerExitCode)). $($child.error)"
    }
    $rawLog = [IO.FileInfo]::new($proof.logPath)
    if (!$rawLog.Exists) { throw "Missing raw log '$rawLog'." }
    if ($rawLog.Length -eq 0) { throw "Raw log '$rawLog' is empty." }
    foreach ($key in $facts.Keys) {
        if ($facts[$key] -isnot [long] -and $facts[$key] -isnot [int]) { throw "Missing or invalid result field: $key" }
    }
    if ($facts.blenderPid -le 0) { throw 'Invalid Blender PID.' }
    if (![object]::Equals($facts.blenderPid, $render.pid)) {
        throw "result.json pid $($facts.blenderPid) differs from evidence.render.pid $(ConvertTo-Json -InputObject $render.pid -Compress)."
    }
    if (!(Test-ClockSample $proof.after) -or $proof.before.qpf -ne $proof.after.qpf -or
        $facts.qpf -ne $proof.before.qpf) { throw 'Parent/Blender clock frequencies or end bracket disagree.' }
    if ($proof.before.qpcAfter -gt $facts.renderStartTicks -or $facts.renderStartTicks -gt $facts.scoreStartTicks -or
        $facts.scoreStartTicks -ge $facts.scoreEndTicks -or $facts.scoreEndTicks -gt $facts.renderEndTicks -or
        $facts.renderEndTicks -gt $proof.after.qpcBefore) { throw 'Render or score interval is outside its enclosing clock reads.' }
    $proof.passed = $proof.errors.Count -eq 0
} catch {
    $proof.errors.Add($_.Exception.Message)
} finally {
    $env:TEMP, $env:TMP, $env:TMPDIR = $oldTemp
    $proof | ConvertTo-Json -Depth 8 | Out-File -LiteralPath $destination -Encoding utf8 -NoClobber
    Write-Output $destination
}
if (!$proof.passed) { throw ($proof.errors -join ' / ') }
