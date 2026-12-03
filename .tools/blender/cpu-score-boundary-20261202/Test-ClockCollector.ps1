#requires -Version 7.4
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
if ([IO.Path]::GetPathRoot($PSScriptRoot) -ne 'D:\') { throw 'Run the fixture from the D: project path.' }
# A sibling fixture exercises the unchanged parent with the project Python and an inert .txt input.
$fixture = Join-Path (Split-Path -Parent $PSScriptRoot) ('clock-collector-test-{0:N}' -f [guid]::NewGuid())
$null = New-Item -ItemType Directory -Path $fixture
try {
    $parent = Join-Path $fixture 'Run-Clock.ps1'
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Run-Clock.ps1') -Destination $parent
    @'
from ctypes import byref, c_longlong, windll
import json
from pathlib import Path
import sys

case = Path(sys.argv[-1]).stem
run = Path(__file__).with_name("clock-run-" + case)
run.mkdir()
print("Diagnostic directory beside check_clock.py:", run.name)
hz, tick = c_longlong(), c_longlong()
assert windll.kernel32.QueryPerformanceFrequency(byref(hz))
assert windll.kernel32.QueryPerformanceCounter(byref(tick))
start, end = tick.value, tick.value + 1
render_pid = {"wrong-pid": 74, "string-pid": "73"}.get(case, 73)
render = dict(pid=render_pid, qpf=hz.value, before=start, after=end)
child = dict(passed=case != "failed-child", pid=73,
             evidence=dict(render=render, scoreStartTicks=start, scoreEndTicks=end))
if not child["passed"]:
    child["error"] = "fixture child failure"
(run / "result.json").write_text(json.dumps(child), encoding="utf-8")
if case not in ("missing-log", "failed-child"):
    (run / "blender.log").write_bytes(b"" if case == "empty-log" else b"offline fixture\n")
if case == "existing-report":
    (run / "collector-clock.json").write_text('{"passed":false,"errors":["preserved report"]}', encoding="utf-8")
sys.exit(0 if child["passed"] else 1)
'@ | Set-Content -LiteralPath (Join-Path $fixture 'check_clock.py') -Encoding utf8NoBOM

    $cases = [ordered]@{
        valid = '^$'
        'missing-log' = '(?=.*blender\.log)(?=.*missing)'
        'empty-log' = '(?=.*blender\.log)(?=.*empty)'
        'wrong-pid' = '(?=.*evidence\.render\.pid)(?=.*\b73\b)(?=.*\b74\b)'
        'string-pid' = 'evidence\.render\.pid'
        'failed-child' = 'fixture child failure'
        'existing-report' = '^preserved report$'
    }
    $failures = @()
    foreach ($case in $cases.Keys) {
        $marker = New-Item -ItemType File -Path (Join-Path $fixture "$case.txt")
        & (Join-Path $PSHOME 'pwsh.exe') -NoProfile -NonInteractive -File $parent -BlenderExe $marker.FullName 2>&1 |
            ForEach-Object { Write-Verbose "$_" }
        $code = $LASTEXITCODE
        $path = Join-Path $fixture "clock-run-$case/collector-clock.json"
        $report = Get-Content -LiteralPath $path -Raw -Encoding utf8 | ConvertFrom-Json
        $reason = $report.errors -join ' / '
        "$case | exit=$code passed=$($report.passed) errors=[$reason]"
        $wantPass = $case -eq 'valid'
        if (($code -eq 0) -ne $wantPass -or ![object]::Equals($report.passed, $wantPass) -or $reason -notmatch $cases[$case]) {
            $failures += $case
        }
    }
    if ($failures) { throw "Unexpected parent results for $($failures -join ', ')." }
} finally {
    $resolved = (Resolve-Path -LiteralPath $fixture).ProviderPath
    if ($resolved -ne $fixture) { throw "Unexpected fixture cleanup path $resolved." }
    Remove-Item -LiteralPath $resolved -Recurse -Force
}
