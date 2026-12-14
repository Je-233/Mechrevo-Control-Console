#requires -Version 7.0
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$projectRoot = [IO.DirectoryInfo]::new($PSScriptRoot).Parent.Parent.FullName
$buildRoot = Join-Path $projectRoot '.build/pri60'
$logs = Join-Path $buildRoot ('logs/' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($logs)
foreach ($key in @('TEMP', 'TMP', 'LOCALAPPDATA', 'APPDATA', 'USERPROFILE', 'DOTNET_CLI_HOME', 'NUGET_PACKAGES',
        'XDG_CONFIG_HOME', 'XDG_CACHE_HOME', 'MSBuildUserExtensionsPath', 'MSBUILDDEBUGPATH', 'NUGET_HTTP_CACHE_PATH',
        'NUGET_PLUGINS_CACHE_PATH', 'NUGET_SCRATCH', 'DOTNET_BUNDLE_EXTRACT_BASE_DIR')) {
    $dir = [IO.Directory]::CreateDirectory((Join-Path $buildRoot "env/$key"))
    [Environment]::SetEnvironmentVariable($key, $dir.FullName, 'Process')
}
$env:DOTNET_ROOT = Join-Path $projectRoot '.tools/dotnet'
$env:DOTNET_ROOT_X64 = $env:DOTNET_ROOT
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE = 'true'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:DOTNET_CLI_USE_MSBUILD_SERVER = '0'
$env:MSBUILDDISABLENODEREUSE = '1'
$env:DOTNET_EnableDiagnostics = '0'
$env:DOTNET_MULTILEVEL_LOOKUP = '0'
$env:DOTNET_NOLOGO = '1'
$env:DOTNET_CLI_UI_LANGUAGE = 'en-US'
$env:NUGET_CERT_REVOCATION_MODE = 'offline'
$localDotnet = Join-Path $env:DOTNET_ROOT 'dotnet.exe'
$projects = @('.tools/main-measurement-2026-11-20/cpu-calibration/CpuCalibration.csproj',
              'tests/PerformanceTuner.Core.Tests/PerformanceTuner.Core.Tests.csproj')
$commonCases = @('BlenderPriorityScopesFullGaming', 'BlenderPriorityEntryKeepsIdentityOnCancel',
                 'BlenderCaptureKeepsSuiteOnDedicatedThreadUntilCleanup')
$diagnosticCases = @(
    'BlenderPriorityRestoresOnCancelAndError', 'BlenderPriorityKeepsSafetyLimits', 'BlenderPriorityReportsChangeFailures',
    'BlenderCaptureCountsPostLaunchWorkInFirstDeadline', 'BlenderCaptureLeavesSkippedWaitCallAbsent',
    'BlenderCaptureRecordsExactFractionalWaitArgument', 'BlenderCaptureRetainsDelayedWaitFailureInEvidence',
    'BlenderCaptureAllowsExactly100MsIncludingReadCosts', 'BlenderCaptureRejects101MsWithFastTemperatureReads',
    'BlenderCaptureRejectsStaleTemperature', 'BlenderCaptureCancelsWhileSynchronousWaitIsBlocked',
    'BlenderCaptureWaitsForInFlightReadBeforeClosingReaders', 'BlenderCaptureRetainsSignaledWaitBeforeStopping',
    'BlenderGaming75KeepsStartingTemperatureBoundary', 'BlenderGaming75StopsAt95InAllThreeChecks',
    'BlenderGaming75Sustained90StopsAtTenSeconds', 'BlenderGaming75Reading89ResetsSustainedTimer',
    'BlenderGaming75CancellationDuringReadTakesPriority', 'BlenderCaptureOfficeAllows125MsIncludingReadCosts',
    'BlenderCaptureOfficeRejects126MsIncludingReadCosts', 'Monster60ProbeKeepsGamingThermalPolicy',
    'BlenderCaptureUsesPinnedCommandsAndSceneOrder', 'BlenderCaptureRunsFourWarmupAndThreeScoringSuites'
)
Write-Output "Build logs: $logs"
Set-Location -LiteralPath $projectRoot
$results = @()
foreach ($variant in 'diagnostic', 'control') {
    $options = @('-p:NuGetAudit=false', '-p:UseSharedCompilation=false', '-p:BuildInParallel=false',
        '-nodeReuse:false', '-m:1', '--tl:off', "-p:DirectoryBuildPropsPath=$PSScriptRoot/Build.props",
        "-p:EnablePriority60Diagnostic=$($variant -eq 'diagnostic')")
    foreach ($project in $projects) {
        $label = [IO.Path]::GetFileNameWithoutExtension($project)
        $log = Join-Path $logs "$variant-$label.txt"
        & $localDotnet restore $project --configfile '.tools/build-environment/NuGet.Offline.Config' `
            --source (Join-Path $projectRoot '.packages') --disable-parallel -p:Configuration=Release @options *> $log
        if ($LASTEXITCODE -ne 0) { throw "Restore failed. See $log" }
        & $localDotnet build $project --no-restore -c Release @options *>> $log
        if ($LASTEXITCODE -ne 0) { throw "Build failed. See $log" }
        Write-Output "$variant $label built"
    }
    $cpuBin = Join-Path $buildRoot "$variant/bin/CpuCalibration/Release/net10.0"
    if ($variant -eq 'control') {
        foreach ($file in 'PerformanceTuner.Core.dll', 'PerformanceTuner.Core.pdb', 'CpuCalibration.deps.json', 'CpuCalibration.runtimeconfig.json') {
            $baseline = Get-FileHash -LiteralPath (Join-Path $cpuBin $file)
            $diagnostic = Get-FileHash -LiteralPath (Join-Path $buildRoot "diagnostic/bin/CpuCalibration/Release/net10.0/$file")
            if ($baseline.Hash -ne $diagnostic.Hash) { throw "Mismatched build input $file" }
        }
    }
    $assembly = Join-Path $buildRoot "$variant/bin/PerformanceTuner.Core.Tests/Release/net10.0/PerformanceTuner.Core.Tests.dll"
    $cases = $commonCases
    if ($variant -eq 'diagnostic') { $cases += $diagnosticCases }
    foreach ($case in $cases) {
        $log = Join-Path $logs "$variant-$case.txt"
        & $localDotnet $assembly --filter $case *> $log
        $code = $LASTEXITCODE
        $lines = [IO.File]::ReadAllLines($log)
        $passed = $code -eq 0 -and $lines -ccontains "PASS $case" -and $lines -ccontains '1/1 passed.'
        $results += [pscustomobject]@{ variant = $variant; name = $case; exitCode = $code; passed = $passed }
        if (!$passed) { Write-Output "FAIL $variant $case" }
    }
}
$results | ConvertTo-Json -AsArray | Set-Content -LiteralPath (Join-Path $logs 'results.json') -Encoding utf8NoBOM
$failed = @($results | Where-Object { !$_.passed }).Count
Write-Output "$($results.Count - $failed)/$($results.Count) offline tests passed"
if ($failed) { exit 1 }
