[CmdletBinding(DefaultParameterSetName='Help')]
param(
    [Parameter(Mandatory,ParameterSetName='Prepare')][switch]$Prepare,
    [Parameter(ParameterSetName='Prepare')][Guid]$PackageId=[Guid]::NewGuid(),
    [Parameter(Mandatory,ParameterSetName='Run')][Guid]$RunPrepared,
    [Parameter(Mandatory,ParameterSetName='Run')][ValidatePattern('\A[0-9A-Fa-f]{64}\z')][string]$ExpectedSha256
)
$ErrorActionPreference='Stop'
[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
if($PSCmdlet.ParameterSetName -ceq 'Help'){
    [Console]::Out.WriteLine('默认仅显示范围，不会连接服务或读取设备。-Prepare 仅从工程内脚本与既有产物生成固定摘要包。现场须另行授权后显式 -RunPrepared <包编号> -ExpectedSha256 <包摘要>；候选为游戏档索引0、一次75 W、有条件一次80 W、30秒无负载；服务可能保存C盘官方档案/日志，无原子控制权。正常取消使用results/<包编号无横线>/cancel.request，不要关闭窗口或强杀。')
    exit 0
}
if($PSVersionTable.PSVersion -lt [version]'7.5' -or -not [Environment]::Is64BitProcess){[Console]::Error.WriteLine('需要PowerShell 7.5+ x64。');exit 2}
$workspace=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
if(-not [StringComparer]::OrdinalIgnoreCase.Equals($workspace,'D:\Tools\Codex\Codex Project\Control Panel-Enhanced​​\Performance Measurement-Module​​')){[Console]::Error.WriteLine('仅支持指定主工程。');exit 2}
. (Join-Path $PSScriptRoot 'FieldPackage.ps1')
try {
    if($PSCmdlet.ParameterSetName -ceq 'Prepare'){
        if(-not $Prepare){throw 'Explicit prepare required.'}
        $result=New-GcuFieldPackage -PackageId $PackageId
    } else {
        $result=Invoke-GcuPreparedPackage -PackageId $RunPrepared -ExpectedSha256 $ExpectedSha256 -CheckHistory {Test-GcuCpuHistory} -Execute {param($package)Invoke-GcuNativePackage $package}
    }
    [Console]::Out.WriteLine(($result|ConvertTo-Json -Depth 5))
    if($result.status -cin @('prepared','diagnostic_completed')){exit 0};exit 1
} catch {[Console]::Error.WriteLine('启动包检查或保存失败；未获得可报告的成功结果。请检查包摘要、输入文件和工程内记录。');exit 2}
