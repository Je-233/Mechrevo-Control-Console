param([ValidateSet('Restore','Build','Test','Script')][string]$Step,
    [ValidateSet('Tests','App','Gpu','Host','Cpu')][string]$Project = 'Tests', [string[]]$Cases)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$taskRoot = [IO.DirectoryInfo]::new($PSScriptRoot).Parent.Parent.FullName
Set-Location -LiteralPath $taskRoot
$env:DOTNET_ROOT = Join-Path $taskRoot '.tools/dotnet'
$env:DOTNET_ROOT_X64 = $env:DOTNET_ROOT
$dotnet = Join-Path $env:DOTNET_ROOT 'dotnet.exe'
$env:PATH = $env:DOTNET_ROOT + ';' + $env:PATH
$env:NUGET_PACKAGES = Join-Path $taskRoot '.packages'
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
$env:VSLANG = '1033'
$env:NUGET_CERT_REVOCATION_MODE = 'offline'
foreach ($name in 'TEMP','TMP','APPDATA','LOCALAPPDATA','USERPROFILE','DOTNET_CLI_HOME','MSBuildUserExtensionsPath','MSBUILDDEBUGPATH','NUGET_HTTP_CACHE_PATH','NUGET_PLUGINS_CACHE_PATH','NUGET_SCRATCH') {
    $directory = [IO.Directory]::CreateDirectory((Join-Path $taskRoot ('.build/gcie/' + $name))).FullName
    [Environment]::SetEnvironmentVariable($name, $directory, 'Process')
}
$evidence = [IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot ($Step + '-' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmssfff')))).FullName
if ($Step -eq 'Script') {
    if (!$Cases) { throw 'Specify offline PowerShell suite names' }
    foreach ($suite in $Cases) {
        if ($suite -cnotmatch '\A(?:ProfileSnapshot|Entry|OfflineFlow|StatusWindow|PersistentMqtt|RunEvidence|SessionRunner|ConnectionIdentity|SocketTransport|FileFirmwareBoundary|FieldPackage|FieldSession|NestedSession|CpuFlow|CpuWork|CpuPackage|CpuIntegration)\z') { throw 'Unknown offline suite' }
        $path = Join-Path $taskRoot ('.tools/gcu-pl1-control/' + $suite + '.Tests.ps1')
        $env:PSModuleAnalysisCachePath = Join-Path $env:LOCALAPPDATA 'module.cache'
        $log = Join-Path $evidence ($suite + '.txt')
        & (Join-Path $PSHOME 'pwsh.exe') -NoProfile -NonInteractive -File $path *> $log
        $code = $LASTEXITCODE
        $tail = @(Get-Content -LiteralPath $log -Tail 2)
        [pscustomobject]@{suite=$suite;exitCode=$code;tail=$tail;log=$log} | ConvertTo-Json -Compress
        if ($code -ne 0) { exit 1 }
    }
    exit 0
}
$projectPath = switch ($Project) {
    'Tests' { 'tests/PerformanceTuner.Core.Tests/PerformanceTuner.Core.Tests.csproj' }
    'Cpu' { (Get-ChildItem -LiteralPath '.tools/main-measurement-2026-11-20/cpu-calibration' -Filter '*.csproj' -File | Select-Object -First 1).FullName }
    'Gpu' { '.tools/main-measurement-2026-11-20/gpu-calibration/GpuCalibration.csproj' }
    'Host' { 'src/PerformanceTuner.CpuControl.Windows/PerformanceTuner.CpuControl.Windows.csproj' }
    default { 'src/PerformanceTuner.App/PerformanceTuner.App.csproj' }
}
$common = @('-p:NuGetAudit=false','-p:UseSharedCompilation=false','-p:BuildInParallel=false','-nodeReuse:false','-m:1','--tl:off',('-p:DirectoryBuildPropsPath=' + (Join-Path $PSScriptRoot 'Build.props')))
$jobs = if ($Step -eq 'Test') { if (!$Cases) { throw 'Specify offline test names' }; $Cases } else { @($projectPath) }
$records = @()
foreach ($job in $jobs) {
    if ($Step -eq 'Restore') { $arguments = @('restore',$job,'--configfile',(Join-Path $taskRoot '.tools/build-environment/NuGet.Offline.Config'),'--source',$env:NUGET_PACKAGES,'--packages',$env:NUGET_PACKAGES,'--disable-parallel','-p:Configuration=Release') + $common }
    elseif ($Step -eq 'Build') { $arguments = @('build',$job,'--no-restore','-c','Release') + $common }
    else { $arguments = @((Join-Path $taskRoot '.build/gci/bin/PerformanceTuner.Core.Tests/Release/net10.0/PerformanceTuner.Core.Tests.dll'),'--filter',$job) }
    $name = if ($Step -eq 'Test') { $job } else { [IO.Path]::GetFileNameWithoutExtension($job) }
    $log = Join-Path $evidence ($name + '.log')
    & $dotnet @arguments *> $log
    $code = $LASTEXITCODE
    $tail = @(Get-Content -LiteralPath $log -Tail 7)
    $passed = $code -eq 0
    if ($Step -eq 'Test') {
        $lines = @(Get-Content -LiteralPath $log)
        $passed = $passed -and $lines -ccontains ('PASS ' + $job) -and $lines -ccontains '1/1 passed.'
    }
    $records += [pscustomobject]@{Name=$name;Step=$Step;ExitCode=$code;Passed=$passed;Log=$log;Tail=$tail}
    $records | ConvertTo-Json -AsArray -Depth 4 | Set-Content -LiteralPath (Join-Path $evidence 'result.json') -Encoding utf8NoBOM
    if (!$passed -or $Step -ne 'Test') { Write-Output "$Step $name exit=$code"; $tail | Write-Output }
}
Write-Output (@($records | Where-Object Passed).Count.ToString() + '/' + $records.Count + ' passed; ' + $evidence)
if (@($records | Where-Object { !$_.Passed }).Count -gt 0) { exit 1 }

