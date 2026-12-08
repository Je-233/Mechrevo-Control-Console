#Requires -Version 7.5
. (Join-Path $PSScriptRoot 'RecoverySource.ps1')
. (Join-Path $PSScriptRoot 'RecoverySession.ps1')
$script:GcuRecoveryPackageRoot=Join-Path $PSScriptRoot 'recovery-packages'
$script:GcuRecoveryToolRoot=$PSScriptRoot

function Get-GcuRecoveryScope {
    return [ordered]@{
        operatingMode=1;profileIndex=0;profileName='Mode1_Profile1';applyRequests=0;restorePl1=80;maxRestoreRequests=1
        maxGetStatus=4;maxObservationGroups=2;load=$false;openOfficialUi=$false;waitSeconds=0;reconnect=$false
        serviceMaySaveOfficialProfileAndLogs=$true;atomicOwnership=$false;formalEligible=$false;unlocksHistory=$false
    }
}

function Get-GcuRecoveryPackageFiles($Source) {
    foreach($relative in @(
        'Invoke-GcuIndependentRecovery.ps1','RecoveryPackage.ps1','RecoverySource.ps1','RecoverySession.ps1','RecoveryEvidence.ps1',
        'ConnectionIdentity.ps1','SocketTransport.ps1','FileFirmwareBoundary.ps1','PersistentMqtt.ps1','StatusWindow.ps1',
        'ProfileSnapshot.ps1','OfflineFlow.ps1','RunEvidence.ps1',
        '../gcu-readonly-state/Preflight.ReadOnly.ps1','../gcu-readonly-state/OffsetProbe.ps1',
        '../gcu-readonly-state/MqttStatus.ps1','../gcu-readonly-state/ReadOnlyState.ps1'
    )){
        $path=[IO.Path]::GetFullPath((Join-Path $script:GcuRecoveryToolRoot $relative));Assert-GcuEvidencePath $path
        [pscustomobject]@{path=[IO.Path]::GetRelativePath($script:GcuEvidenceWorkspace,$path).Replace('\','/');sha256=(Get-FileHash -LiteralPath $path).Hash}
    }
    . (Join-Path $script:GcuRecoveryToolRoot 'FileFirmwareBoundary.ps1')
    foreach($path in Get-GcuFirmwarePackageFiles){
        Assert-GcuEvidencePath $path
        [pscustomobject]@{path=[IO.Path]::GetRelativePath($script:GcuEvidenceWorkspace,$path).Replace('\','/');sha256=(Get-FileHash -LiteralPath $path).Hash}
    }
    foreach($file in $Source.files){[pscustomobject]@{path=$file.path.Replace('\','/');sha256=$file.sha256}}
}

function New-GcuRecoveryPackage {
    param([Guid]$CheckId=[Guid]::NewGuid(),[ValidateScript({$_ -ne [Guid]::Empty})][Guid]$SourceRunId='6eba6d12-7037-4f37-b131-64d72b4d8ccc')
    $source=Read-GcuRecoverySource -SourceRunId $SourceRunId
    $files=@(Get-GcuRecoveryPackageFiles $source)
    $directory=Join-Path $script:GcuRecoveryPackageRoot $CheckId.ToString('N');Assert-GcuEvidencePath $directory
    $manifest=[ordered]@{
        schemaVersion=2;kind='independent_recovery';checkId=$CheckId.ToString('D');status='prepared';executed=$false
        sourceRunId=$source.runId;sourceIdentity=$source.identity;appliedPl1=$source.appliedPl1;createdAtUtc=[DateTimeOffset]::UtcNow.ToString('O');files=$files
        runtime=@{powershellVersion=$PSVersionTable.PSVersion.ToString();framework=[Runtime.InteropServices.RuntimeInformation]::FrameworkDescription;processArchitecture=[Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture.ToString()}
        scope=(Get-GcuRecoveryScope)
    }
    [void][IO.Directory]::CreateDirectory($directory)
    $path=Join-Path $directory 'package.json'
    Write-GcuEvidenceFile $path ([Text.Encoding]::UTF8.GetBytes(($manifest|ConvertTo-Json -Depth 10)))
    return [pscustomobject]@{status='prepared';executed=$false;checkId=$CheckId.ToString('D');path=$path;sha256=(Get-FileHash -LiteralPath $path).Hash}
}

function Invoke-GcuPreparedRecovery {
    [CmdletBinding()]
    param([Parameter(Mandatory)][Guid]$CheckId,
        [Parameter(Mandatory)][ValidatePattern('\A[0-9A-Fa-f]{64}\z')][string]$ExpectedSha256,
        [Parameter(Mandatory)][scriptblock]$Execute)
    $directory=Join-Path $script:GcuRecoveryPackageRoot $CheckId.ToString('N')
    $path=Join-Path $directory 'package.json';Assert-GcuEvidencePath $path
    $bytes=[IO.File]::ReadAllBytes($path)
    if([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)) -ine $ExpectedSha256){throw 'Recovery package digest changed.'}
    $package=[Text.Encoding]::UTF8.GetString($bytes)|ConvertFrom-Json -DateKind String
    if($package.schemaVersion -notin @(1,2) -or $package.kind -cne 'independent_recovery' -or $package.checkId -cne $CheckId.ToString('D') -or $package.status -cne 'prepared' -or $package.executed -ne $false){throw 'Invalid recovery package.'}
    if($package.runtime.powershellVersion -cne $PSVersionTable.PSVersion.ToString() -or $package.runtime.framework -cne [Runtime.InteropServices.RuntimeInformation]::FrameworkDescription -or $package.runtime.processArchitecture -cne [Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture.ToString()){throw 'Recovery package runtime changed.'}
    $scope=Get-GcuRecoveryScope
    if($package.scope.PSObject.Properties.Name.Count -ne $scope.Count){throw 'Recovery scope changed.'}
    foreach($name in $scope.Keys){if($package.scope.$name -cne $scope[$name]){throw 'Recovery scope changed.'}}
    $source=Read-GcuRecoverySource -SourceRunId $package.sourceRunId
    if($package.sourceRunId -cne $source.runId -or $package.sourceIdentity -cne $source.identity){throw 'Recovery source changed.'}
    if($package.PSObject.Properties.Name -ccontains 'appliedPl1'){
        if($package.appliedPl1 -notin @(60,75) -or $package.appliedPl1 -ne $source.appliedPl1){throw 'Recovery source power changed.'}
    }elseif($package.schemaVersion -ne 1 -or $source.appliedPl1 -ne 75){throw 'Recovery source power missing.'}
    $files=@(Get-GcuRecoveryPackageFiles $source)
    if($files.Count -ne $package.files.Count){throw 'Recovery input list changed.'}
    for($i=0;$i -lt $files.Count;$i++){
        if($files[$i].path -cne $package.files[$i].path -or $files[$i].sha256 -cne $package.files[$i].sha256){throw 'Recovery input changed.'}
    }
    Write-GcuEvidenceFile (Join-Path $directory 'launch.once') ([Text.Encoding]::UTF8.GetBytes([DateTimeOffset]::UtcNow.ToString('O')))
    $result=[ordered]@{checkId=$CheckId.ToString('D');sourceRunId=$source.runId;status='launch_failed';path=$null;error=$null}
    try {
        $reply=& $Execute $package $source
        $result.status=[string]$reply.status;$result.path=[string]$reply.path
    } catch {$result.error=ConvertTo-GcuRecoveryError $_ 'Launch' 'launch_failed'}
    Write-GcuEvidenceFile (Join-Path $directory 'launch-completion.json') ([Text.Encoding]::UTF8.GetBytes(($result|ConvertTo-Json -Depth 6)))
    return [pscustomobject]$result
}

function Invoke-GcuRecoveryFieldSession {
    param([Parameter(Mandatory)]$Source,[Parameter(Mandatory)][Guid]$CheckId,
        [Parameter(Mandatory)][hashtable]$ConnectionBoundary,[Parameter(Mandatory)][hashtable]$Files,
        [Parameter(Mandatory)][hashtable]$Transport)
    . (Join-Path $script:GcuRecoveryToolRoot 'ConnectionIdentity.ps1')
    $fieldContext=New-GcuConnectionContext -Boundary $ConnectionBoundary
    try {
        if($fieldContext.identity -cne $Source.identity){throw 'Current service instance differs from original evidence.'}
        $readIdentity={Read-GcuConnectionIdentity -Context $fieldContext -OwnEndpoint (& $Transport.OwnEndpoint)}
        return Invoke-GcuRecoverySession -Source $Source -CheckId $CheckId -Transport $Transport -ClientId $fieldContext.clientId -Username $fieldContext.username -Password $fieldContext.password -ReadIdentity $readIdentity -ReadSnapshot $Files.ReadSnapshot -ReadFirmware $Files.ReadFirmware -InputKind field_diagnostic
    } finally {$fieldContext.username=$null;$fieldContext.password=$null}
}

function Invoke-GcuNativeRecoveryPackage($Package,$Source) {
    if(-not $IsWindows -or -not [Environment]::Is64BitProcess){throw 'Windows x64 required.'}
    $runtime=Join-Path $script:GcuRecoveryPackageRoot ($Package.checkId.Replace('-','')+'/runtime');Assert-GcuEvidencePath $runtime
    foreach($name in @('TEMP','TMP','APPDATA','LOCALAPPDATA','USERPROFILE','DOTNET_CLI_HOME','XDG_CACHE_HOME','XDG_CONFIG_HOME')){
        $directory=Join-Path $runtime $name;[void][IO.Directory]::CreateDirectory($directory)
        [Environment]::SetEnvironmentVariable($name,$directory,'Process')
    }
    $env:PSModuleAnalysisCachePath=Join-Path $runtime 'module.cache';$env:POWERSHELL_TELEMETRY_OPTOUT='1';$env:POWERSHELL_UPDATECHECK='Off';$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
    . (Join-Path $script:GcuRecoveryToolRoot 'ConnectionIdentity.ps1')
    . (Join-Path $script:GcuRecoveryToolRoot 'SocketTransport.ps1')
    . (Join-Path $script:GcuRecoveryToolRoot 'FileFirmwareBoundary.ps1')
    $run=Invoke-GcuRecoveryFieldSession -Source $Source -CheckId ([Guid]$Package.checkId) -ConnectionBoundary (New-GcuConnectionNativeBoundary) -Files (New-GcuFileFirmwareBoundary) -Transport (New-GcuSocketTransport)
    return [pscustomobject]@{status=$run.result.status;path=$run.path}
}
