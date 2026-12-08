[CmdletBinding(DefaultParameterSetName='Help')]
param(
    [Parameter(Mandatory,ParameterSetName='Prepare')][switch]$Prepare,
    [Parameter(ParameterSetName='Prepare')][Guid]$CheckId=[Guid]::NewGuid(),
    [Parameter(ParameterSetName='Prepare')][ValidateScript({$_ -ne [Guid]::Empty})]
    [Guid]$SourceRunId='6eba6d12-7037-4f37-b131-64d72b4d8ccc',
    [Parameter(Mandatory,ParameterSetName='Run')][Guid]$RunPrepared,
    [Parameter(Mandatory,ParameterSetName='Run')][ValidatePattern('\A[0-9A-Fa-f]{64}\z')][string]$ExpectedSha256
)
$ErrorActionPreference='Stop'
[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
if($PSCmdlet.ParameterSetName -ceq 'Help'){
    [Console]::Out.WriteLine('默认仅显示范围，不连接服务或读取设备。-Prepare -SourceRunId <非空Guid> 只核对工程内来源证据并准备独立恢复包，默认6eba，兼容077；支持75 W v1/v2/monster和60 W monster写后未尝试恢复的failed/unconfirmed完整来源。现场需另行许可后显式 -RunPrepared <CheckId> -ExpectedSha256 <摘要>，来源及appliedPl1由包绑定且不可覆盖：原80全等则零写，原appliedPl1(60或75)全等才最多一次80并固定读回；其他为冲突零写。无负载、无60/75请求、无重连，不修改原失败。官方服务可能保存C盘档案/日志。正常取消使用recovery-checks/<CheckId无横线>/cancel.request。')
    exit 0
}
if($PSVersionTable.PSVersion -lt [version]'7.5' -or -not [Environment]::Is64BitProcess){[Console]::Error.WriteLine('需要PowerShell 7.5+ x64。');exit 2}
$workspace=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
if(-not [StringComparer]::OrdinalIgnoreCase.Equals($workspace,'D:\Tools\Codex\Codex Project\Control Panel-Enhanced​​\Performance Measurement-Module​​')){[Console]::Error.WriteLine('仅支持指定主工程。');exit 2}
try {
    . (Join-Path $PSScriptRoot 'RecoveryPackage.ps1')
    if($PSCmdlet.ParameterSetName -ceq 'Prepare'){
        if(-not $Prepare){throw 'Explicit prepare required.'}
        $reply=New-GcuRecoveryPackage -CheckId $CheckId -SourceRunId $SourceRunId
    } else {
        $reply=Invoke-GcuPreparedRecovery -CheckId $RunPrepared -ExpectedSha256 $ExpectedSha256 -Execute {param($package,$source)Invoke-GcuNativeRecoveryPackage $package $source}
    }
    [Console]::Out.WriteLine(($reply|ConvertTo-Json -Depth 6))
    if($reply.status -cin @('prepared','diagnostic_completed')){exit 0};exit 1
} catch {[Console]::Error.WriteLine('独立恢复包检查或保存失败；未获得成功结果。请检查工程内原件、包摘要和本次记录。');exit 2}
