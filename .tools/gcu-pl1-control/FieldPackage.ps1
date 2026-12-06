#Requires -Version 7.5
. (Join-Path $PSScriptRoot 'RunEvidence.ps1')
. (Join-Path $PSScriptRoot 'MeasurementHistory.ps1')
$script:GcuPackageRoot=Join-Path $PSScriptRoot 'packages'
$script:GcuPackageToolRoot=$PSScriptRoot

function Get-GcuFieldPackageFiles {
    $paths=@(
        'Invoke-GcuPl1Diagnostic.ps1','FieldPackage.ps1','FieldSession.ps1','ConnectionIdentity.ps1','SocketTransport.ps1','FileFirmwareBoundary.ps1',
        'SessionRunner.ps1','PersistentMqtt.ps1','StatusWindow.ps1','ProfileSnapshot.ps1','OfflineFlow.ps1','RunEvidence.ps1','MeasurementHistory.ps1',
        '../gcu-readonly-state/Preflight.ReadOnly.ps1','../gcu-readonly-state/OffsetProbe.ps1','../gcu-readonly-state/MqttStatus.ps1','../gcu-readonly-state/ReadOnlyState.ps1'
    )
    foreach($relative in $paths){
        $path=[IO.Path]::GetFullPath((Join-Path $script:GcuPackageToolRoot $relative));Assert-GcuEvidencePath $path
        [pscustomobject]@{path=[IO.Path]::GetRelativePath($script:GcuEvidenceWorkspace,$path);sha256=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash}
    }
    . (Join-Path $script:GcuPackageToolRoot 'FileFirmwareBoundary.ps1')
    foreach($path in Get-GcuFirmwarePackageFiles){
        Assert-GcuEvidencePath $path
        [pscustomobject]@{path=[IO.Path]::GetRelativePath($script:GcuEvidenceWorkspace,$path);sha256=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash}
    }
    Get-GcuHistoryPackageFiles
}

function New-GcuFieldPackage {
    param([Guid]$PackageId=[Guid]::NewGuid())
    $dir=Join-Path $script:GcuPackageRoot $PackageId.ToString('N');Assert-GcuEvidencePath $dir
    $files=@(Get-GcuFieldPackageFiles)
    $manifest=[ordered]@{
        schemaVersion=1;packageId=$PackageId.ToString('D');status='prepared';executed=$false
        createdAtUtc=[DateTimeOffset]::UtcNow.ToString('O');files=$files
        runtime=@{powershellVersion=$PSVersionTable.PSVersion.ToString();framework=[Runtime.InteropServices.RuntimeInformation]::FrameworkDescription;processArchitecture=[Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture.ToString()}
        scope=@{operatingMode=1;profileIndex=0;profileName='Mode1_Profile1';applyPl1=75;restorePl1=80;waitSeconds=30;load=$false;openOfficialUi=$false;serviceMaySaveOfficialProfileAndLogs=$true;atomicOwnership=$false;requestCorrelated=$false;serviceFreshnessConfirmed=$false;formalEligible=$false}
    }
    [void][IO.Directory]::CreateDirectory($dir)
    $path=Join-Path $dir 'package.json';Write-GcuEvidenceFile $path ([Text.Encoding]::UTF8.GetBytes(($manifest|ConvertTo-Json -Depth 8)))
    return [pscustomobject]@{status='prepared';executed=$false;packageId=$PackageId.ToString('D');path=$path;sha256=(Get-FileHash -LiteralPath $path).Hash}
}

function Invoke-GcuPreparedPackage {
    param([Parameter(Mandatory)][Guid]$PackageId,[Parameter(Mandatory)][ValidatePattern('\A[0-9A-Fa-f]{64}\z')][string]$ExpectedSha256,
        [Parameter(Mandatory)][scriptblock]$CheckHistory,[Parameter(Mandatory)][scriptblock]$Execute)
    $dir=Join-Path $script:GcuPackageRoot $PackageId.ToString('N');$path=Join-Path $dir 'package.json';Assert-GcuEvidencePath $path
    $bytes=[IO.File]::ReadAllBytes($path)
    if([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)) -ine $ExpectedSha256){throw 'Prepared package digest changed.'}
    $package=[Text.Encoding]::UTF8.GetString($bytes)|ConvertFrom-Json -DateKind String
    if($package.schemaVersion -ne 1 -or $package.packageId -cne $PackageId.ToString('D') -or $package.executed -ne $false -or $package.status -cne 'prepared'){throw 'Invalid prepared package.'}
    if($package.runtime.powershellVersion -cne $PSVersionTable.PSVersion.ToString() -or $package.runtime.framework -cne [Runtime.InteropServices.RuntimeInformation]::FrameworkDescription -or $package.runtime.processArchitecture -cne [Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture.ToString()){throw 'Prepared runtime changed.'}
    $current=@(Get-GcuFieldPackageFiles)
    if($current.Count -ne $package.files.Count){throw 'Prepared file list changed.'}
    for($i=0;$i -lt $current.Count;$i++){
        if($current[$i].path -cne $package.files[$i].path -or $current[$i].sha256 -cne $package.files[$i].sha256){throw 'Prepared input changed.'}
    }
    & $CheckHistory|Out-Null
    Write-GcuEvidenceFile (Join-Path $dir 'launch.once') ([Text.Encoding]::UTF8.GetBytes([DateTimeOffset]::UtcNow.ToString('O')))
    $result=[ordered]@{packageId=$PackageId.ToString('D');status='launch_failed';runPath=$null}
    try {
        $reply=& $Execute $package
        $result.status=[string]$reply.status;$result.runPath=[string]$reply.path
    } catch {}
    Write-GcuEvidenceFile (Join-Path $dir 'launch-completion.json') ([Text.Encoding]::UTF8.GetBytes(($result|ConvertTo-Json)))
    return [pscustomobject]$result
}

function Invoke-GcuNativePackage {
    param([Parameter(Mandatory)]$Package)
    if(-not $IsWindows -or -not [Environment]::Is64BitProcess){throw 'Windows x64 required.'}
    $runtime=Join-Path $script:GcuPackageRoot ($Package.packageId.Replace('-','')+'/runtime');Assert-GcuEvidencePath $runtime
    foreach($name in @('TEMP','TMP','APPDATA','LOCALAPPDATA','USERPROFILE','DOTNET_CLI_HOME','XDG_CACHE_HOME','XDG_CONFIG_HOME')){
        $directory=Join-Path $runtime $name;[void][IO.Directory]::CreateDirectory($directory);[Environment]::SetEnvironmentVariable($name,$directory,'Process')
    }
    $env:PSModuleAnalysisCachePath=Join-Path $runtime 'module.cache';$env:POWERSHELL_TELEMETRY_OPTOUT='1';$env:POWERSHELL_UPDATECHECK='Off';$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
    . (Join-Path $script:GcuPackageToolRoot 'ConnectionIdentity.ps1')
    . (Join-Path $script:GcuPackageToolRoot 'SocketTransport.ps1')
    . (Join-Path $script:GcuPackageToolRoot 'FileFirmwareBoundary.ps1')
    . (Join-Path $script:GcuPackageToolRoot 'FieldSession.ps1')
    $transport=New-GcuSocketTransport
    $files=New-GcuFileFirmwareBoundary
    $run=Invoke-GcuFieldSession -RunId ([Guid]$Package.packageId) -ConnectionBoundary (New-GcuConnectionNativeBoundary) -Files $files -Transport $transport
    return [pscustomobject]@{status=$run.result.status;path=$run.path}
}
