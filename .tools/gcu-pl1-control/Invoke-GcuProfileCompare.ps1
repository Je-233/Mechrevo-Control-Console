[CmdletBinding(DefaultParameterSetName='Help')]
param(
    [Parameter(Mandatory,ParameterSetName='Compare')][string]$BaselineProfile,
    [Parameter(Mandatory,ParameterSetName='Compare')][string]$CurrentProfile,
    [Parameter(Mandatory,ParameterSetName='Compare')][string]$BaselineMainOption,
    [Parameter(Mandatory,ParameterSetName='Compare')][string]$CurrentMainOption,
    [Parameter(Mandatory,ParameterSetName='Compare')][ValidateSet('Applied','Restored')][string]$Phase
)
$ErrorActionPreference='Stop'
[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
if($PSCmdlet.ParameterSetName -ceq 'Help'){
    [Console]::Out.WriteLine('离线比较：-BaselineProfile <JSON> -CurrentProfile <JSON> -BaselineMainOption <文件> -CurrentMainOption <文件> -Phase Applied|Restored。只读取显式文件，不查询服务或硬件。')
    exit 0
}
. (Join-Path $PSScriptRoot 'ProfileSnapshot.ps1')
try {
    $baseline=ConvertFrom-GcuProfileBytes ([IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $BaselineProfile).Path)) ([IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $BaselineMainOption).Path))
    $current=ConvertFrom-GcuProfileBytes ([IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $CurrentProfile).Path)) ([IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $CurrentMainOption).Path))
    $comparison=Compare-GcuProfileSnapshot $baseline $current $Phase
    $result=[ordered]@{
        inputKind='offline_files';phase=$Phase;matched=$comparison.matched;differences=$comparison.differences
        baselineProfileSha256=$baseline.profileSha256;currentProfileSha256=$current.profileSha256
        baselineMainOptionSha256=$baseline.mainOptionSha256;currentMainOptionSha256=$current.mainOptionSha256
        hardwareVerified=$false;writable=$false;recoveryConfirmed=$false
    }
    [Console]::Out.WriteLine(($result|ConvertTo-Json -Depth 4 -Compress))
    if($comparison.matched){exit 0};exit 1
} catch {
    [Console]::Error.WriteLine('无法读取或严格解析比较文件。未查询服务或硬件。');exit 2
}
