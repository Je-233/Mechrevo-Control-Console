param(
    [Parameter(Mandatory)][string] $LogName,
    [Parameter(Mandatory)][string[]] $GoArguments
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$package = Split-Path -Parent $PSScriptRoot
$workspace = (Resolve-Path -LiteralPath (Join-Path $package '..\..\..')).Path
$env:GOROOT = Join-Path $workspace '.tools\go'
$settings = [ordered]@{
    GOPROXY = 'off'; GOSUMDB = 'off'; GOTOOLCHAIN = 'local'; GOTELEMETRY = 'off'
    GOENV = 'off'; CGO_ENABLED = '0'; GOFLAGS = '-mod=readonly'; GOWORK = 'off'
    GOOS = 'windows'; GOARCH = 'amd64'
    GOPATH = (Join-Path $PSScriptRoot 'p'); GOCACHE = (Join-Path $PSScriptRoot 'c')
    GOMODCACHE = (Join-Path $PSScriptRoot 'modules'); GOTMPDIR = (Join-Path $PSScriptRoot 't')
    TEMP = (Join-Path $PSScriptRoot 't'); TMP = (Join-Path $PSScriptRoot 't')
    APPDATA = (Join-Path $PSScriptRoot 'a'); LOCALAPPDATA = (Join-Path $PSScriptRoot 'l')
    USERPROFILE = (Join-Path $PSScriptRoot 'u')
}
foreach ($entry in $settings.GetEnumerator()) {
    [Environment]::SetEnvironmentVariable($entry.Key, $entry.Value, 'Process')
    if ($entry.Value.StartsWith($PSScriptRoot, [StringComparison]::OrdinalIgnoreCase)) {
        $null = New-Item -ItemType Directory -Path $entry.Value -Force
    }
}
$verification = Join-Path $package 'verification\go'
$null = New-Item -ItemType Directory -Path $verification -Force
$log = Join-Path $verification ($LogName + '.log')
$record = Join-Path $verification ($LogName + '.json')
if ((Test-Path -LiteralPath $log) -or (Test-Path -LiteralPath $record)) {
    throw 'Go evidence already exists; use a new LogName.'
}
$source = Join-Path $package 'source'
Set-Location -LiteralPath $source
$goExe = Join-Path $env:GOROOT 'bin\go.exe'
$started = [DateTimeOffset]::Now
& $goExe @GoArguments *> $log
$code = $LASTEXITCODE
[ordered]@{
    Executable = $goExe; Arguments = $GoArguments; WorkingDirectory = $source
    Environment = $settings; GOROOT = $env:GOROOT
    Started = $started.ToString('o'); Finished = [DateTimeOffset]::Now.ToString('o')
    ExitCode = $code; Log = $log; LogSHA256 = (Get-FileHash -LiteralPath $log -Algorithm SHA256).Hash
} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $record -Encoding utf8
Get-Content -LiteralPath $log -Tail 24
Write-Output "Go exit code: $code; evidence: $record"
exit $code
