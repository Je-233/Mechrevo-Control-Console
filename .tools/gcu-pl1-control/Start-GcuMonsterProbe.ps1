[CmdletBinding(DefaultParameterSetName='Help')]
param(
    [Parameter(Mandatory,ParameterSetName='Start')][Guid]$PackageId,
    [Parameter(Mandatory,ParameterSetName='Start')][ValidatePattern('\A[0-9A-Fa-f]{64}\z')][string]$ExpectedSha256,
    [switch]$Gaming60
)

function Invoke-GcuMonsterLaunch {
    param([Guid]$Id,[string]$Hash,[scriptblock]$Verify,[scriptblock]$Cancelled,[scriptblock]$Elevate,[switch]$Gaming60)
    $receipt=& $Verify $Id $Hash ([bool]$Gaming60)
    if($receipt.status -cne 'verified' -or $receipt.packageId -cne $Id.ToString('D') -or $receipt.sha256 -cne $Hash.ToUpperInvariant()) { throw 'Monster verification receipt mismatch.' }
    if(& $Cancelled){return $null}
    & $Elevate $Id $Hash ([bool]$Gaming60)
}

if($MyInvocation.InvocationName -eq '.'){return}
$ErrorActionPreference='Stop'
if($PSCmdlet.ParameterSetName -eq 'Help'){
    Write-Output '固定monster短诊断包装。默认75 W；-Gaming60选择固定60 W及其独立基准。-PackageId <新候选编号> -ExpectedSha256 <摘要>：先以普通权限核对独立基准，再请求一次隐藏UAC并等待完整收尾。取消写evidence/monster-launch/<编号N>/cancel.request；本包装不会重试。现场须另行确认。'
    exit 0
}
if(-not $IsWindows -or -not [Environment]::Is64BitProcess -or $PSVersionTable.PSVersion -lt [version]'7.5'){exit 2}
$workspace=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
if(-not [StringComparer]::OrdinalIgnoreCase.Equals($workspace,'D:\Tools\Codex\Codex Project\Control Panel-Enhanced​​\Performance Measurement-Module​​')){exit 2}
if(([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){throw 'Start the monster wrapper without elevation; it verifies before requesting UAC.'}
$launchRoot=Join-Path $PSScriptRoot ('evidence/monster-launch/'+$PackageId.ToString('N'))
foreach($name in 'TEMP','TMP','APPDATA','LOCALAPPDATA','USERPROFILE','DOTNET_CLI_HOME','XDG_CACHE_HOME','XDG_CONFIG_HOME'){
    $path=Join-Path $launchRoot $name;[void][IO.Directory]::CreateDirectory($path);[Environment]::SetEnvironmentVariable($name,$path,'Process')
}
$env:PSModuleAnalysisCachePath=Join-Path $launchRoot 'module.cache'
$env:POWERSHELL_TELEMETRY_OPTOUT='1';$env:POWERSHELL_UPDATECHECK='Off';$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
. (Join-Path $PSScriptRoot 'CpuPackage.ps1')
$process=$null
try{
    Assert-GcuEvidencePath $launchRoot
    Write-GcuEvidenceFile (Join-Path $launchRoot 'launch-intent.json') ([Text.Encoding]::UTF8.GetBytes((@{packageId=$PackageId.ToString('D');sha256=$ExpectedSha256.ToUpperInvariant();atUtc=[DateTimeOffset]::UtcNow.ToString('O')}|ConvertTo-Json)))
    $process=Invoke-GcuMonsterLaunch -Id $PackageId -Hash $ExpectedSha256 -Gaming60:$Gaming60 -Verify {
        param($id,$hash,$gaming60)
        $receipt=Test-GcuCpuAppBaseline $id $hash -MonsterProbe -Gaming60:$gaming60
        Write-GcuEvidenceFile (Join-Path $launchRoot 'verification.json') ([Text.Encoding]::UTF8.GetBytes(($receipt|ConvertTo-Json)))
        return $receipt
    } -Cancelled {Test-Path -LiteralPath (Join-Path $launchRoot 'cancel.request')} -Elevate {
        param($id,$hash,$gaming60)
        $entry=Join-Path $PSScriptRoot 'Invoke-GcuMonsterProbe.ps1'
        Start-Process -FilePath 'C:\Program Files\PowerShell\7\pwsh.exe' -Verb RunAs -WindowStyle Hidden -WorkingDirectory $workspace -PassThru `
            -ArgumentList (@('-NoProfile','-NonInteractive','-File',('"'+$entry+'"'),'-RunPrepared',$id.ToString('D'),'-ExpectedSha256',$hash)+@(if($gaming60){'-Gaming60'}))
    }
    if($null -eq $process){Write-Output 'Cancelled before elevation.';exit 1}
    $runPath=Join-Path $script:GcuEvidenceResults $PackageId.ToString('N');$sent=$false
    while(-not $process.HasExited){
        if(-not $sent -and (Test-Path -LiteralPath (Join-Path $launchRoot 'cancel.request')) -and (Test-Path -LiteralPath (Join-Path $runPath 'started.once'))){
            $cancelPath=Join-Path $runPath 'cancel.request';Assert-GcuEvidencePath $cancelPath
            if(-not(Test-Path -LiteralPath $cancelPath)){Write-GcuEvidenceFile $cancelPath ([Text.Encoding]::UTF8.GetBytes('cancel'))};$sent=$true
        }
        Start-Sleep -Milliseconds 100;$process.Refresh()
    }
    $process.WaitForExit();$code=$process.ExitCode
    Write-GcuEvidenceFile (Join-Path $launchRoot 'exit.json') ([Text.Encoding]::UTF8.GetBytes((@{exitCode=$code;atUtc=[DateTimeOffset]::UtcNow.ToString('O')}|ConvertTo-Json)))
    exit $code
}catch{[Console]::Error.WriteLine('Monster launch did not complete; keep the launch and run evidence. No retry was made.');exit 2}
finally{if($null -ne $process){$process.Dispose()}}
