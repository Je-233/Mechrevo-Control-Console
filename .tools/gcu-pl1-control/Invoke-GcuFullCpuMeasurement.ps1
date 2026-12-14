[CmdletBinding(DefaultParameterSetName='Help')]
param(
    [Parameter(Mandatory,ParameterSetName='Prepare')][switch]$Prepare,
    [Parameter(ParameterSetName='Prepare')][Guid]$PackageId=[Guid]::NewGuid(),
    [Parameter(Mandatory,ParameterSetName='Run')][Guid]$RunPrepared,
    [Parameter(Mandatory,ParameterSetName='Verify')][Guid]$VerifyPrepared,
    [Parameter(Mandatory,ParameterSetName='Run')][Parameter(Mandatory,ParameterSetName='Verify')][ValidatePattern('\A[0-9A-Fa-f]{64}\z')][string]$ExpectedSha256,
    [Parameter(Mandatory,ParameterSetName='Prepare')][Parameter(Mandatory,ParameterSetName='Run')][Parameter(Mandatory,ParameterSetName='Verify')][ValidateSet(60,75)][int]$AppliedPl1
)
$ErrorActionPreference='Stop'
[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
if($PSCmdlet.ParameterSetName -eq 'Help'){
    [Console]::Out.WriteLine('单档完整CPU入口。Prepare/VerifyPrepared/RunPrepared均显式指定-AppliedPl1 60|75；Verify/Run另需-ExpectedSha256。Prepare仅固定工程内输入，Verify只核对本档独立完整基准和当前输入。Run仅消费一次新包：游戏Profile-1、4预热+3计分、每套monster/junkshop/classroom，清理后条件恢复80 W。正常现场请通过普通权限Start-GcuFullCpuMeasurement.ps1前台包装启动；取消写本档launch目录cancel.request并等待，不得强杀。不会续第二档或GPU，formalEligible=false。')
    exit 0
}
if($PSVersionTable.PSVersion -lt [version]'7.5' -or -not [Environment]::Is64BitProcess){exit 2}
$workspace=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
if(-not [StringComparer]::OrdinalIgnoreCase.Equals($workspace,'D:\Tools\Codex\Codex Project\Control Panel-Enhanced​​\Performance Measurement-Module​​')){exit 2}
$runtime=Join-Path $PSScriptRoot ('evidence/full-cpu-entry-'+[Guid]::NewGuid().ToString('N'))
foreach($name in 'TEMP','TMP','APPDATA','LOCALAPPDATA','USERPROFILE','DOTNET_CLI_HOME','XDG_CACHE_HOME','XDG_CONFIG_HOME'){
    $path=Join-Path $runtime $name;[void][IO.Directory]::CreateDirectory($path);[Environment]::SetEnvironmentVariable($name,$path,'Process')
}
$env:PSModuleAnalysisCachePath=Join-Path $runtime 'module.cache'
$env:POWERSHELL_TELEMETRY_OPTOUT='1';$env:POWERSHELL_UPDATECHECK='Off';$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
. (Join-Path $PSScriptRoot 'CpuPackage.ps1')
if($PSCmdlet.ParameterSetName -eq 'Run'){
    $logRoot=Join-Path $PSScriptRoot ('evidence/full-cpu-launch/'+$RunPrepared.ToString('N'));Assert-GcuEvidencePath $logRoot
    [void][IO.Directory]::CreateDirectory($logRoot)
    $outFile=[IO.StreamWriter]::new([IO.FileStream]::new((Join-Path $logRoot 'run.stdout.json'),[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::Read),[Text.UTF8Encoding]::new($false));$outFile.AutoFlush=$true
    $errFile=[IO.StreamWriter]::new([IO.FileStream]::new((Join-Path $logRoot 'run.stderr.txt'),[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::Read),[Text.UTF8Encoding]::new($false));$errFile.AutoFlush=$true
    [Console]::SetOut($outFile);[Console]::SetError($errFile)
}
try{
    if($PSCmdlet.ParameterSetName -eq 'Prepare'){
        if(-not $Prepare){throw 'Explicit prepare required.'}
        $result=New-GcuCpuPackage -PackageId $PackageId -FullMeasurement -Gaming60:($AppliedPl1 -eq 60)
    }elseif($PSCmdlet.ParameterSetName -eq 'Verify'){
        $result=Test-GcuCpuAppBaseline -PackageId $VerifyPrepared -ExpectedSha256 $ExpectedSha256 -FullMeasurement -Gaming60:($AppliedPl1 -eq 60)
    }else{
        $result=Invoke-GcuPreparedCpuPackage -PackageId $RunPrepared -ExpectedSha256 $ExpectedSha256 -FullMeasurement -Gaming60:($AppliedPl1 -eq 60) -CheckHistory {Test-GcuCpuHistory} -Execute {param($package,$hash)Invoke-GcuNativeCpuPackage $package $hash}
    }
    [Console]::Out.WriteLine(($result|ConvertTo-Json -Depth 8))
    if($result.status -in @('prepared','verified','diagnostic_completed')){exit 0};exit 1
}catch{[Console]::Error.WriteLine('完整CPU包或恢复历史检查失败；请保留原件，没有可报告的完整成功结果。');exit 2}
