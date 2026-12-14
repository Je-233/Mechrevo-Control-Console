[CmdletBinding(DefaultParameterSetName='Help')]
param(
    [Parameter(Mandatory,ParameterSetName='Start')][Guid]$PackageId,
    [Parameter(Mandatory,ParameterSetName='Start')][ValidatePattern('\A[0-9A-Fa-f]{64}\z')][string]$ExpectedSha256,
    [Parameter(Mandatory,ParameterSetName='Start')][ValidateSet(60,75)][int]$AppliedPl1
)
function Invoke-GcuFullCpuLaunch {
    param([Guid]$Id,[string]$Hash,[ValidateSet(60,75)][int]$AppliedPl1,[scriptblock]$Verify,[scriptblock]$Cancelled,[scriptblock]$Elevate)
    $kind="cpu_gaming${AppliedPl1}_4w3s_v1"
    $receipt=& $Verify $Id $Hash $AppliedPl1 $kind
    if($receipt.status -cne 'verified' -or $receipt.packageId -cne $Id.ToString('D') -or $receipt.sha256 -cne $Hash.ToUpperInvariant() -or
        $receipt.applyPl1 -ne $AppliedPl1 -or $receipt.measurementKind -cne $kind){throw 'Full CPU verification receipt mismatch.'}
    if(& $Cancelled){return $null}
    $process=& $Elevate $Id $Hash $AppliedPl1 $kind
    if($null -eq $process){throw 'Full CPU launch state is unknown.'}
    return $process
}
if($MyInvocation.InvocationName -eq '.'){return}
$ErrorActionPreference='Stop'
if($PSCmdlet.ParameterSetName -eq 'Help'){
    Write-Output '单档完整CPU前台包装。-PackageId <新候选编号> -ExpectedSha256 <摘要> -AppliedPl1 60|75：普通权限先核对本档独立完整基准，再请求一次隐藏UAC并等待清理、条件恢复和完整退出。取消写evidence/full-cpu-launch/<编号N>/cancel.request并等待；不得强杀。不重试、不自动续第二档或GPU。正式现场须另定具名范围。'
    exit 0
}
if(-not $IsWindows -or -not [Environment]::Is64BitProcess -or $PSVersionTable.PSVersion -lt [version]'7.5'){exit 2}
$workspace=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
if(-not [StringComparer]::OrdinalIgnoreCase.Equals($workspace,'D:\Tools\Codex\Codex Project\Control Panel-Enhanced​​\Performance Measurement-Module​​')){exit 2}
if(([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){throw 'Start this wrapper without elevation; it verifies before requesting UAC.'}
$launchRoot=Join-Path $PSScriptRoot ('evidence/full-cpu-launch/'+$PackageId.ToString('N'))
foreach($name in 'TEMP','TMP','APPDATA','LOCALAPPDATA','USERPROFILE','DOTNET_CLI_HOME','XDG_CACHE_HOME','XDG_CONFIG_HOME'){
    $path=Join-Path $launchRoot $name;[void][IO.Directory]::CreateDirectory($path);[Environment]::SetEnvironmentVariable($name,$path,'Process')
}
$env:PSModuleAnalysisCachePath=Join-Path $launchRoot 'module.cache'
$env:POWERSHELL_TELEMETRY_OPTOUT='1';$env:POWERSHELL_UPDATECHECK='Off';$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
. (Join-Path $PSScriptRoot 'CpuPackage.ps1')
$process=$null;$kind="cpu_gaming${AppliedPl1}_4w3s_v1";$code=2;$nativeCode=$null
$state='launch_unconfirmed';$intentWritten=$false;$cancelError=$false
try{
    Assert-GcuEvidencePath $launchRoot
    Write-GcuEvidenceFile (Join-Path $launchRoot 'launch-intent.json') ([Text.Encoding]::UTF8.GetBytes((@{
        packageId=$PackageId.ToString('D');sha256=$ExpectedSha256.ToUpperInvariant();applyPl1=$AppliedPl1;measurementKind=$kind;atUtc=[DateTimeOffset]::UtcNow.ToString('O')
    }|ConvertTo-Json)))
    $intentWritten=$true
    $process=Invoke-GcuFullCpuLaunch -Id $PackageId -Hash $ExpectedSha256 -AppliedPl1 $AppliedPl1 -Verify {
        param($id,$hash,$power,$measurementKind)
        $receipt=Test-GcuCpuAppBaseline $id $hash -FullMeasurement -Gaming60:($power -eq 60)
        $receipt|Add-Member -NotePropertyName atUtc -NotePropertyValue ([DateTimeOffset]::UtcNow.ToString('O'))
        Write-GcuEvidenceFile (Join-Path $launchRoot 'verification.json') ([Text.Encoding]::UTF8.GetBytes(($receipt|ConvertTo-Json)))
        return $receipt
    } -Cancelled {Test-Path -LiteralPath (Join-Path $launchRoot 'cancel.request')} -Elevate {
        param($id,$hash,$power,$measurementKind)
        $entry=Join-Path $PSScriptRoot 'Invoke-GcuFullCpuMeasurement.ps1'
        Start-Process -FilePath 'C:\Program Files\PowerShell\7\pwsh.exe' -Verb RunAs -WindowStyle Hidden -WorkingDirectory $workspace -PassThru `
            -ArgumentList @('-NoProfile','-NonInteractive','-File',('"'+$entry+'"'),'-RunPrepared',$id.ToString('D'),'-ExpectedSha256',$hash,'-AppliedPl1',[string]$power)
    }
    if($null -eq $process){$state='cancelled_before_elevation';$code=1}
    else{
        $runPath=Join-Path $script:GcuEvidenceResults $PackageId.ToString('N');$sent=$false
        while(-not $process.HasExited){
            try{
                if(-not $sent -and (Test-Path -LiteralPath (Join-Path $launchRoot 'cancel.request')) -and (Test-Path -LiteralPath (Join-Path $runPath 'started.once'))){
                    $sent=$true
                    $cancelPath=Join-Path $runPath 'cancel.request';Assert-GcuEvidencePath $cancelPath
                    if(-not(Test-Path -LiteralPath $cancelPath)){Write-GcuEvidenceFile $cancelPath ([Text.Encoding]::UTF8.GetBytes('cancel'))}
                }
            }catch{$cancelError=$true}
            Start-Sleep -Milliseconds 100;$process.Refresh()
        }
        $nativeCode=$process.ExitCode;$code=if($cancelError){2}else{$nativeCode};$state='exited'
    }
}catch{[Console]::Error.WriteLine('完整CPU包装未确认完成，请保留启动和运行原件；没有重试。')}
finally{
    if($null -ne $process){
        try{$process.WaitForExit();$nativeCode=$process.ExitCode}finally{$process.Dispose()}
    }
    if($intentWritten){
        Write-GcuEvidenceFile (Join-Path $launchRoot 'exit.json') ([Text.Encoding]::UTF8.GetBytes((@{
            packageId=$PackageId.ToString('D');sha256=$ExpectedSha256.ToUpperInvariant();applyPl1=$AppliedPl1;measurementKind=$kind;
            status=$state;exitCode=$code;nativeExitCode=$nativeCode;cancellationForwardingFailed=$cancelError;atUtc=[DateTimeOffset]::UtcNow.ToString('O')
        }|ConvertTo-Json)))
    }
}
exit $code
