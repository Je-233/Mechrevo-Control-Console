[CmdletBinding(DefaultParameterSetName='Help')]
param(
    [Parameter(Mandatory,ParameterSetName='Replay')][string]$ReplayStatus,
    [Parameter(Mandatory,ParameterSetName='Query')][switch]$QueryService
)
$ErrorActionPreference='Stop'
[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
if($PSCmdlet.ParameterSetName -ceq 'Help'){
    [Console]::Out.WriteLine('用法：-ReplayStatus <Fan/Status JSON文件> 只做离线回放；-QueryService 显式查询一次本机服务缓存。不会采集固件或写入功耗。')
    exit 0
}
if($PSVersionTable.PSVersion -lt [version]'7.5' -or -not [Environment]::Is64BitProcess){
    [Console]::Error.WriteLine('需要 PowerShell 7.5+ x64。'); exit 2
}
. (Join-Path $PSScriptRoot 'MqttStatus.ps1')
. (Join-Path $PSScriptRoot 'OffsetProbe.ps1')
. (Join-Path $PSScriptRoot 'ReadOnlyState.ps1')
if($PSCmdlet.ParameterSetName -ceq 'Replay'){
    try{$json=[IO.File]::ReadAllText((Resolve-Path -LiteralPath $ReplayStatus -ErrorAction Stop).Path,[Text.UTF8Encoding]::new($false,$true))}
    catch{[Console]::Error.WriteLine('无法读取回放文件。');exit 2}
    $result=Get-GcuReadOnlyState -StatusJson $json
}else{
    if(-not $QueryService){[Console]::Error.WriteLine('必须显式指定 -QueryService。');exit 2}
    $workspace=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
    $expected='D:\Tools\Codex\Codex Project\Control Panel-Enhanced​​\Performance Measurement-Module​​'
    if(-not [StringComparer]::OrdinalIgnoreCase.Equals($workspace,$expected)){
        [Console]::Error.WriteLine('仅支持在指定主工程内调用查询入口。');exit 2
    }
    $runtime=Join-Path $PSScriptRoot 'runtime'
    $directories=@{TEMP='temp';TMP='temp';APPDATA='appdata';LOCALAPPDATA='localappdata';USERPROFILE='userprofile';DOTNET_CLI_HOME='dotnet';XDG_CACHE_HOME='cache';XDG_CONFIG_HOME='config'}
    foreach($name in $directories.Keys){
        $path=Join-Path $runtime $directories[$name];[void][IO.Directory]::CreateDirectory($path)
        [Environment]::SetEnvironmentVariable($name,$path,'Process')
    }
    $env:PSModuleAnalysisCachePath=Join-Path $runtime 'module-analysis.cache'
    $env:POWERSHELL_TELEMETRY_OPTOUT='1';$env:DOTNET_CLI_TELEMETRY_OPTOUT='1';$env:POWERSHELL_UPDATECHECK='Off'
    . (Join-Path $PSScriptRoot 'Preflight.ReadOnly.ps1')
    $boundary=New-GcuNativeBoundary
    $boundary.QueryStatus={param($clientId,$username,$password) Invoke-GcuStatusOnce -ClientId $clientId -Username $username -Password $password}
    $result=Get-GcuReadOnlyState -Boundary $boundary
}
[Console]::Out.WriteLine(($result|ConvertTo-Json -Depth 8 -Compress))
if($result.service.code -cin @('cached_status_received','replayed_status')){exit 0}
exit 1
