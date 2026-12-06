[CmdletBinding(DefaultParameterSetName='Help')]
param(
    [Parameter(Mandatory,ParameterSetName='Prepare')][switch]$Prepare,
    [Parameter(ParameterSetName='Prepare')][Guid]$PackageId=[Guid]::NewGuid(),
    [Parameter(Mandatory,ParameterSetName='Run')][Guid]$RunPrepared,
    [Parameter(Mandatory,ParameterSetName='Verify')][Guid]$VerifyPrepared,
    [Parameter(Mandatory,ParameterSetName='Run')][Parameter(Mandatory,ParameterSetName='Verify')][ValidatePattern('\A[0-9A-Fa-f]{64}\z')][string]$ExpectedSha256,
    [switch]$Gaming60
)
$ErrorActionPreference='Stop'
[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
if($PSCmdlet.ParameterSetName -eq 'Help'){
    [Console]::Out.WriteLine('默认仅显示范围。默认75 W；-Gaming60选择固定60 W及其独立基准。-Prepare仅固定工程内输入；-VerifyPrepared <编号> -ExpectedSha256 <摘要>仅核对独立monster基准和当前输入；-RunPrepared <编号> -ExpectedSha256 <摘要>显式运行新的CPU负载包，现场须另定许可。游戏索引0、一次monster；BEGIN后5秒/负载前20秒取先到，250ms目标能量，非正式成绩。清理确认后条件恢复80 W，不打开官方窗口。正常停止创建本轮results/<编号无横线>/cancel.request后等待收尾。')
    exit 0
}
if($PSVersionTable.PSVersion -lt [version]'7.5' -or -not [Environment]::Is64BitProcess){exit 2}
$workspace=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
if(-not [StringComparer]::OrdinalIgnoreCase.Equals($workspace,'D:\Tools\Codex\Codex Project\Control Panel-Enhanced​​\Performance Measurement-Module​​')){exit 2}
$runtime=Join-Path $PSScriptRoot ('evidence/monster-entry-'+[Guid]::NewGuid().ToString('N'))
foreach($name in @('TEMP','TMP','APPDATA','LOCALAPPDATA','USERPROFILE','DOTNET_CLI_HOME','XDG_CACHE_HOME','XDG_CONFIG_HOME')){
    $path=Join-Path $runtime $name;[void][IO.Directory]::CreateDirectory($path);[Environment]::SetEnvironmentVariable($name,$path,'Process')
}
$env:PSModuleAnalysisCachePath=Join-Path $runtime 'module.cache';$env:POWERSHELL_TELEMETRY_OPTOUT='1';$env:POWERSHELL_UPDATECHECK='Off';$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
. (Join-Path $PSScriptRoot 'CpuPackage.ps1')
if($PSCmdlet.ParameterSetName -eq 'Run'){
    $logRoot=Join-Path $PSScriptRoot ('evidence/monster-launch/'+$RunPrepared.ToString('N'));Assert-GcuEvidencePath $logRoot
    [void][IO.Directory]::CreateDirectory($logRoot)
    $outFile=[IO.StreamWriter]::new([IO.FileStream]::new((Join-Path $logRoot 'run.stdout.json'),[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::Read),[Text.UTF8Encoding]::new($false));$outFile.AutoFlush=$true
    $errFile=[IO.StreamWriter]::new([IO.FileStream]::new((Join-Path $logRoot 'run.stderr.txt'),[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::Read),[Text.UTF8Encoding]::new($false));$errFile.AutoFlush=$true
    [Console]::SetOut($outFile);[Console]::SetError($errFile)
}
try{
    if($PSCmdlet.ParameterSetName -eq 'Prepare'){
        if(-not $Prepare){throw 'Explicit prepare required.'}
        $result=New-GcuCpuPackage -PackageId $PackageId -MonsterProbe -Gaming60:$Gaming60
    }elseif($PSCmdlet.ParameterSetName -eq 'Verify'){
        $result=Test-GcuCpuAppBaseline -PackageId $VerifyPrepared -ExpectedSha256 $ExpectedSha256 -MonsterProbe -Gaming60:$Gaming60
    }else{
        $result=Invoke-GcuPreparedCpuPackage -PackageId $RunPrepared -ExpectedSha256 $ExpectedSha256 -MonsterProbe -Gaming60:$Gaming60 -CheckHistory {Test-GcuCpuHistory} -Execute {param($package,$hash)Invoke-GcuNativeCpuPackage $package $hash}
    }
    [Console]::Out.WriteLine(($result|ConvertTo-Json -Depth 8))
    if($result.status -in @('prepared','verified','diagnostic_completed')){exit 0};exit 1
}catch{[Console]::Error.WriteLine('CPU诊断包或恢复历史检查失败；没有可报告的成功结果。请保留本轮证据。');exit 2}

