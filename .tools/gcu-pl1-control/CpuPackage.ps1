#Requires -Version 7.5
. (Join-Path $PSScriptRoot 'FieldPackage.ps1')
$script:GcuCpuPackageRoot=Join-Path $PSScriptRoot 'packages'
$script:GcuCpuAppBaselinePath=Join-Path $PSScriptRoot 'app-input-baseline.json'
$script:GcuMonsterBaselinePath=Join-Path $PSScriptRoot 'monster-input-baseline.json'
$script:GcuMonster60BaselinePath=Join-Path $PSScriptRoot 'monster60-input-baseline.json'
$script:GcuFull60BaselinePath=Join-Path $PSScriptRoot 'full60-input-baseline.json'
$script:GcuFull75BaselinePath=Join-Path $PSScriptRoot 'full75-input-baseline.json'
function Get-GcuFullCpuScope {
    param([ValidateSet(60,75)][int]$Pl1)
    return @{kind="cpu_gaming${Pl1}_4w3s_v1";operatingMode=1;profileIndex=0;applyPl1=$Pl1;restorePl1=80;warmups=4;scoring=3;
        scenes=@('monster','junkshop','classroom');energyIntervalMilliseconds=250;load=$true;openOfficialUi=$false;
        serviceMaySaveOfficialProfileAndLogs=$true;formalEligible=$false}
}
function Get-GcuMonsterScope {
    param([switch]$Gaming60)
    return @{kind=$(if($Gaming60){'cpu_gaming60_monster_probe_v1'}else{'cpu_gaming75_monster_probe_v1'});operatingMode=1;profileIndex=0;applyPl1=$(if($Gaming60){60}else{75});restorePl1=80;
        scenes=@('monster');outerSuites=1;internalWarmups=1;fullAttempts=1;afterBeginMilliseconds=5000;totalMilliseconds=20000;energyIntervalMilliseconds=250;
        maximumStartingTemperatureCelsius=80;instantStopTemperatureCelsius=95;sustainedTemperatureCelsius=90;sustainedDurationMilliseconds=10000;
        load=$true;openOfficialUi=$false;serviceMaySaveOfficialProfileAndLogs=$true;formalEligible=$false}
}
function Get-GcuCpuAppPackageFiles {
    $directory=Join-Path $script:GcuEvidenceWorkspace '.build/pf/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64'
    Assert-GcuEvidencePath $directory
    $pending=[Collections.Generic.Stack[string]]::new();$pending.Push($directory)
    while($pending.Count){
        foreach($item in Get-ChildItem -LiteralPath $pending.Pop() -Force){
            Assert-GcuEvidencePath $item.FullName
            if($item.PSIsContainer){$pending.Push($item.FullName)}else{$item.FullName}
        }
    }
}
function Get-GcuCpuPackageFiles {
    param([switch]$FullMeasurement)
    $paths=[Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach($file in Get-GcuFieldPackageFiles){$null=$paths.Add((Join-Path $script:GcuEvidenceWorkspace $file.path))}
    foreach($path in Get-GcuCpuAppPackageFiles){$null=$paths.Add($path)}
    foreach($name in @('CpuPackage.ps1','CpuWork.ps1','Invoke-GcuCpuDiagnostic.ps1','Invoke-GcuMonsterProbe.ps1','Start-GcuMonsterProbe.ps1',
        'Invoke-GcuFullCpuMeasurement.ps1','Start-GcuFullCpuMeasurement.ps1')){$null=$paths.Add((Join-Path $PSScriptRoot $name))}
    $calibration=Get-GcuCpuCalibrationPath
    foreach($file in Get-ChildItem -LiteralPath ([IO.Path]::GetDirectoryName($calibration)) -File){
        if($file.Extension -in @('.dll','.json')){$null=$paths.Add($file.FullName)}
    }
    foreach($relative in @('.tools/dotnet/dotnet.exe','.tools/blender/local-launcher-offline-v1/asset-manifest.json',
        '.tools/blender/local-launcher-offline-v1/metadata.json','.tools/blender/local-launcher-offline-v1/benchmark-launcher-cli.exe',
        '.tools/blender/score-stage-v1/main.py','.build/cb/install/blender.exe',
        '.build/cb/install/blender_cpu_check.dll','.build/cb/install/python313.dll','.build/cb/install/python3.dll',
        '.tools/main-measurement-2026-11-20/cpu-temperature/deps/PawnIOLib.dll',
        '.tools/main-measurement-2026-11-20/cpu-temperature/deps/IntelMSR.bin')){
        $null=$paths.Add((Join-Path $script:GcuEvidenceWorkspace $relative))
    }
    if($FullMeasurement){
        foreach($relative in @('.tools/dotnet/host/fxr','.tools/dotnet/shared/Microsoft.NETCore.App')){
            foreach($file in Get-ChildItem -LiteralPath (Join-Path $script:GcuEvidenceWorkspace $relative) -Recurse -File){
                Assert-GcuEvidencePath $file.FullName
                $null=$paths.Add($file.FullName)
            }
        }
    }
    $assets=Get-Content -LiteralPath (Join-Path $script:GcuEvidenceWorkspace '.tools/blender/local-launcher-offline-v1/asset-manifest.json') -Raw|ConvertFrom-Json
    foreach($item in $assets.files){
        $path=[IO.Path]::GetFullPath((Join-Path (Join-Path $script:GcuEvidenceWorkspace '.tools/blender') $item.path));Assert-GcuEvidencePath $path
        if((Get-FileHash -LiteralPath $path).Hash -cne $item.sha256){throw 'Pinned CPU asset changed.'}
        $null=$paths.Add($path)
    }
    $install=Join-Path $script:GcuEvidenceWorkspace '.build/cb/install';Assert-GcuEvidencePath $install
    foreach($file in Get-ChildItem -LiteralPath $install -File -Force){
        if($file.Extension -ieq '.dll'){$null=$paths.Add($file.FullName)}
    }
    foreach($relative in @('.build/cb/install/blender.shared','.build/cb/install/5.2',
        '.tools/q/blender-benchmark-launcher/scenes','.tools/q/blender-benchmark-launcher/benchmark-scripts')){
        $directory=Join-Path $script:GcuEvidenceWorkspace $relative;Assert-GcuEvidencePath $directory
        $pending=[Collections.Generic.Stack[string]]::new();$pending.Push($directory)
        while($pending.Count){
            foreach($item in Get-ChildItem -LiteralPath $pending.Pop() -Force){
                Assert-GcuEvidencePath $item.FullName
                if($item.PSIsContainer){$pending.Push($item.FullName)}else{$null=$paths.Add($item.FullName)}
            }
        }
    }
    foreach($path in @($paths)|Sort-Object){
        Assert-GcuEvidencePath $path
        [pscustomobject]@{path=[IO.Path]::GetRelativePath($script:GcuEvidenceWorkspace,$path);sha256=(Get-FileHash -LiteralPath $path).Hash}
    }
}
function New-GcuCpuPackage {
    param([Guid]$PackageId=[Guid]::NewGuid(),[switch]$MonsterProbe,[switch]$Gaming60,[switch]$FullMeasurement)
    if(($FullMeasurement -and $MonsterProbe) -or ($Gaming60 -and -not($MonsterProbe -or $FullMeasurement))){throw 'Select one CPU measurement type.'}
    $files=if($FullMeasurement){@(Get-GcuCpuPackageFiles -FullMeasurement)}else{@(Get-GcuCpuPackageFiles)}
    $dir=Join-Path $script:GcuCpuPackageRoot $PackageId.ToString('N');Assert-GcuEvidencePath $dir
    $manifest=[ordered]@{schemaVersion=2;packageId=$PackageId.ToString('D');status='prepared';executed=$false;inputKind='field_diagnostic';
        createdAtUtc=[DateTimeOffset]::UtcNow.ToString('O');files=$files
        runtime=@{powershellVersion=$PSVersionTable.PSVersion.ToString();framework=[Runtime.InteropServices.RuntimeInformation]::FrameworkDescription;processArchitecture=[Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture.ToString()}
        scope=@{kind='cpu_gaming75_4w3s';operatingMode=1;profileIndex=0;applyPl1=75;restorePl1=80;warmups=4;scoring=3;load=$true;openOfficialUi=$false;serviceMaySaveOfficialProfileAndLogs=$true;formalEligible=$false}}
    if($MonsterProbe){$manifest.schemaVersion=3;$manifest.scope=Get-GcuMonsterScope -Gaming60:$Gaming60}
    if($FullMeasurement){$manifest.schemaVersion=4;$manifest.scope=Get-GcuFullCpuScope -Pl1 $(if($Gaming60){60}else{75})}
    [void][IO.Directory]::CreateDirectory($dir)
    $path=Join-Path $dir 'package.json'
    Write-GcuEvidenceFile $path ([Text.Encoding]::UTF8.GetBytes(($manifest|ConvertTo-Json -Depth 10)))
    return [pscustomobject]@{status='prepared';executed=$false;packageId=$manifest.packageId;path=$path;sha256=(Get-FileHash -LiteralPath $path).Hash}
}
function Read-GcuPreparedCpuPackage {
    param([Parameter(Mandatory)][Guid]$PackageId,[Parameter(Mandatory)][string]$ExpectedSha256,[switch]$MonsterProbe,[switch]$Gaming60,[switch]$FullMeasurement)
    if(($FullMeasurement -and $MonsterProbe) -or ($Gaming60 -and -not($MonsterProbe -or $FullMeasurement))){throw 'Select one CPU measurement type.'}
    if($PackageId -eq [Guid]::Empty -or $ExpectedSha256 -cnotmatch '\A[0-9A-Fa-f]{64}\z'){throw 'CPU package identity invalid.'}
    $dir=Join-Path $script:GcuCpuPackageRoot $PackageId.ToString('N');$path=Join-Path $dir 'package.json';Assert-GcuEvidencePath $path
    $bytes=[IO.File]::ReadAllBytes($path)
    if([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)) -cne $ExpectedSha256.ToUpperInvariant()){throw 'CPU package changed.'}
    $package=[Text.Encoding]::UTF8.GetString($bytes)|ConvertFrom-Json -Depth 20 -DateKind String
    $version=if($FullMeasurement){4}elseif($MonsterProbe){3}else{2};$kind=if($FullMeasurement){(Get-GcuFullCpuScope -Pl1 $(if($Gaming60){60}else{75})).kind}elseif($MonsterProbe){(Get-GcuMonsterScope -Gaming60:$Gaming60).kind}else{'cpu_gaming75_4w3s'}
    if($package.schemaVersion -ne $version -or $package.packageId -cne $PackageId.ToString('D') -or $package.scope.kind -cne $kind -or $package.inputKind -cne 'field_diagnostic' -or $package.status -cne 'prepared' -or $package.executed -ne $false){throw 'Not a prepared CPU package.'}
    $scope=@{operatingMode=1;profileIndex=0;applyPl1=75;restorePl1=80;warmups=4;scoring=3;load=$true;openOfficialUi=$false;serviceMaySaveOfficialProfileAndLogs=$true;formalEligible=$false}
    if($MonsterProbe){$scope=Get-GcuMonsterScope -Gaming60:$Gaming60;if(@($package.scope.PSObject.Properties).Count -ne $scope.Count){throw 'Monster scope fields changed.'}}
    if($FullMeasurement){$scope=Get-GcuFullCpuScope -Pl1 $(if($Gaming60){60}else{75});if(@($package.scope.PSObject.Properties).Count -ne $scope.Count){throw 'Full CPU scope fields changed.'}}
    foreach($key in $scope.Keys){
        $actual=$package.scope.$key;$expected=$scope[$key]
        if($expected -is [array]){if($actual -isnot [array] -or ($actual|ConvertTo-Json -Compress -AsArray) -cne ($expected|ConvertTo-Json -Compress -AsArray)){throw 'CPU scope changed.'};continue}
        if(($expected -is [bool] -and $actual -isnot [bool]) -or ($expected -is [int] -and $actual -isnot [long] -and $actual -isnot [int]) -or $actual -ne $expected){throw 'CPU scope changed.'}
    }
    if($package.runtime.powershellVersion -cne $PSVersionTable.PSVersion.ToString() -or $package.runtime.framework -cne [Runtime.InteropServices.RuntimeInformation]::FrameworkDescription -or $package.runtime.processArchitecture -cne [Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture.ToString()){throw 'CPU runtime changed.'}
    return $package
}
function Assert-GcuCpuPackageInputs($Expected,$Actual) {
    if($Actual.Count -ne $Expected.Count){throw 'CPU package input list changed.'}
    for($i=0;$i -lt $Actual.Count;$i++){
        if($Actual[$i].path -cne $Expected[$i].path -or $Actual[$i].sha256 -cne $Expected[$i].sha256){throw 'CPU input changed.'}
    }
}
function Test-GcuCpuAppBaseline {
    param([Parameter(Mandatory)][Guid]$PackageId,[Parameter(Mandatory)][string]$ExpectedSha256,[switch]$MonsterProbe,[switch]$Gaming60,[switch]$FullMeasurement)
    if(($FullMeasurement -and $MonsterProbe) -or ($Gaming60 -and -not($MonsterProbe -or $FullMeasurement))){throw 'Select one CPU measurement type.'}
    $baselinePath=if($FullMeasurement){if($Gaming60){$script:GcuFull60BaselinePath}else{$script:GcuFull75BaselinePath}}elseif($Gaming60){$script:GcuMonster60BaselinePath}elseif($MonsterProbe){$script:GcuMonsterBaselinePath}else{$script:GcuCpuAppBaselinePath}
    Assert-GcuEvidencePath $baselinePath
    $record=Get-Content -LiteralPath $baselinePath -Raw|ConvertFrom-Json -Depth 4
    $baselineId=[Guid]::Empty
    if($record.schemaVersion -ne 1 -or -not [Guid]::TryParseExact([string]$record.packageId,'D',[ref]$baselineId) -or $baselineId -eq [Guid]::Empty -or $baselineId -eq $PackageId){throw 'App CPU baseline identity invalid.'}
    $baseline=Read-GcuPreparedCpuPackage $baselineId $record.sha256 -MonsterProbe:$MonsterProbe -Gaming60:$Gaming60 -FullMeasurement:$FullMeasurement
    $candidate=Read-GcuPreparedCpuPackage $PackageId $ExpectedSha256 -MonsterProbe:$MonsterProbe -Gaming60:$Gaming60 -FullMeasurement:$FullMeasurement
    foreach($name in 'scope','runtime'){
        $keys=@($baseline.$name.PSObject.Properties.Name)
        if($keys.Count -ne @($candidate.$name.PSObject.Properties.Name).Count){throw 'App CPU baseline fields changed.'}
        foreach($key in $keys){
            if($null -eq $candidate.$name.PSObject.Properties[$key] -or ($candidate.$name.$key|ConvertTo-Json -Compress) -cne ($baseline.$name.$key|ConvertTo-Json -Compress)){throw 'App CPU baseline value changed.'}
        }
    }
    Assert-GcuCpuPackageInputs $baseline.files $candidate.files
    $currentFiles=if($FullMeasurement){@(Get-GcuCpuPackageFiles -FullMeasurement)}else{@(Get-GcuCpuPackageFiles)}
    Assert-GcuCpuPackageInputs $candidate.files $currentFiles
    foreach($id in @($baselineId,$PackageId)){
        $dir=Join-Path $script:GcuCpuPackageRoot $id.ToString('N')
        foreach($path in @((Join-Path $dir 'launch.once'),(Join-Path $dir 'launch-completion.json'),
            (Join-Path $script:GcuEvidenceResults $id.ToString('N')),
            (Join-Path $script:GcuEvidenceWorkspace ('outputs/cpu-gpu/'+$id.ToString('D')+'.json')))){
            Assert-GcuEvidencePath $path
            if(Test-Path -LiteralPath $path){throw 'App CPU baseline or candidate already used.'}
        }
    }
    $receipt=[pscustomobject]@{schemaVersion=1;status='verified';executed=$false;packageId=$PackageId.ToString('D');sha256=$ExpectedSha256.ToUpperInvariant();
        baselinePackageId=$baselineId.ToString('D');baselineSha256=$record.sha256.ToUpperInvariant();inputCount=$candidate.files.Count}
    if($FullMeasurement){$receipt|Add-Member -NotePropertyName applyPl1 -NotePropertyValue $candidate.scope.applyPl1;$receipt|Add-Member -NotePropertyName measurementKind -NotePropertyValue $candidate.scope.kind}
    return $receipt
}
function Invoke-GcuPreparedCpuPackage {
    param([Parameter(Mandatory)][Guid]$PackageId,[Parameter(Mandatory)][string]$ExpectedSha256,
        [Parameter(Mandatory)][scriptblock]$CheckHistory,[Parameter(Mandatory)][scriptblock]$Execute,[switch]$MonsterProbe,[switch]$Gaming60,[switch]$FullMeasurement)
    $package=Read-GcuPreparedCpuPackage $PackageId $ExpectedSha256 -MonsterProbe:$MonsterProbe -Gaming60:$Gaming60 -FullMeasurement:$FullMeasurement
    $currentFiles=if($FullMeasurement){@(Get-GcuCpuPackageFiles -FullMeasurement)}else{@(Get-GcuCpuPackageFiles)}
    Assert-GcuCpuPackageInputs $package.files $currentFiles
    $dir=Join-Path $script:GcuCpuPackageRoot $PackageId.ToString('N')
    $marker=Join-Path $dir 'launch.once';Assert-GcuEvidencePath $marker
    if([IO.File]::Exists($marker)){throw 'CPU launch already attempted.'}
    & $CheckHistory|Out-Null
    Write-GcuEvidenceFile $marker ([Text.Encoding]::UTF8.GetBytes([DateTimeOffset]::UtcNow.ToString('O')))
    $reply=[ordered]@{packageId=$package.packageId;status='launch_failed';runPath=$null}
    try{
        $run=& $Execute $package $ExpectedSha256.ToUpperInvariant()
        $reply.status=[string]$run.status;$reply.runPath=[string]$run.path
    }catch{
        $reply.launchError=[ordered]@{stage='execute';category='launch_failed';exceptionType=$_.Exception.GetType().FullName;
            scriptFile=[IO.Path]::GetFileName($_.InvocationInfo.ScriptName);lineNumber=$_.InvocationInfo.ScriptLineNumber}
        if($_.Exception.Data.Contains('GcuPreflightCode')){
            $candidate=$_.Exception.Data['GcuPreflightCode']
            if($candidate -is [string] -and $candidate -cin @('requires_admin','source_mismatch','service_unavailable','official_ui_open','client_conflict','branch_mismatch',
                'process_instance_unavailable','process_instance_changed','query_failed','query_unconfirmed','unexpected_error')){$reply.launchError.preflightCode=$candidate}
        }
    }
    Write-GcuEvidenceFile (Join-Path $dir 'launch-completion.json') ([Text.Encoding]::UTF8.GetBytes(($reply|ConvertTo-Json)))
    return [pscustomobject]$reply
}
function Invoke-GcuNativeCpuPackage {
    param([Parameter(Mandatory)]$Package,[Parameter(Mandatory)][string]$PackageSha256)
    . (Join-Path $PSScriptRoot 'ConnectionIdentity.ps1')
    . (Join-Path $PSScriptRoot 'SocketTransport.ps1')
    . (Join-Path $PSScriptRoot 'FileFirmwareBoundary.ps1')
    . (Join-Path $PSScriptRoot 'FieldSession.ps1')
    . (Join-Path $PSScriptRoot 'CpuWork.ps1')
    if(-not $IsWindows -or -not [Environment]::Is64BitProcess){throw 'Windows x64 required.'}
    $transport=New-GcuSocketTransport
    $files=New-GcuFileFirmwareBoundary
    $calibration=Get-GcuCpuCalibrationPath
    $monster=$Package.schemaVersion -eq 3;$full=$Package.schemaVersion -eq 4;$gaming60=$Package.scope.applyPl1 -eq 60
    $run=Invoke-GcuFieldSession -Transport $transport -RunId ([Guid]$Package.packageId) -ConnectionBoundary (New-GcuConnectionNativeBoundary) -Files $files -ApplyPl1 $Package.scope.applyPl1 `
            -CpuWork {param($session,$evidence,$accept,$previous)
                Invoke-GcuCpuSessionWork -Session $session -Run $evidence -ObserveDuringWork $accept -Previous $previous -Executable $calibration -PackageSha256 $PackageSha256 -InputKind field_diagnostic -MonsterProbe:$monster -Gaming60:$gaming60 -FullMeasurement:$full
            }
    Complete-GcuCpuDiagnostic -Run $run -PackageSha256 $PackageSha256 -MonsterProbe:$monster -Gaming60:$gaming60 -FullMeasurement:$full|Out-Null
    return @{status=$run.result.status;path=$run.path}
}
function Complete-GcuCpuDiagnostic {
    param([Parameter(Mandatory)]$Run,[Parameter(Mandatory)][string]$PackageSha256,[switch]$MonsterProbe,[switch]$Gaming60,[switch]$FullMeasurement)
    $files=@(foreach($file in Get-ChildItem -LiteralPath $Run.path -File|Sort-Object Name){
        if($file.Extension -in @('.json','.bin') -or $file.Name -eq 'started.once'){
            Assert-GcuEvidencePath $file.FullName
            [pscustomobject]@{path=[IO.Path]::GetRelativePath($script:GcuEvidenceWorkspace,$file.FullName);sha256=(Get-FileHash -LiteralPath $file.FullName).Hash}
        }
    })
    $requestPath=Join-Path $Run.path 'cpu-request.json';$capture=$null
    if([IO.File]::Exists($requestPath)){$capture=(Get-Content -LiteralPath $requestPath -Raw|ConvertFrom-Json).captureId}
    $summary=[ordered]@{schemaVersion=1;kind='gcu_cpu_diagnostic';runId=$Run.runId;captureId=$capture;inputKind=$Run.result.inputKind;packageSha256=$PackageSha256;
        status=$Run.result.status;recovery=$Run.result.recovery;closed=$Run.result.closed;evidenceComplete=$Run.result.evidenceComplete;
        measurementCompleted=($null -ne $Run.result.work -and $Run.result.work.measurementCompleted);cleanupConfirmed=($null -ne $Run.result.work -and $Run.result.work.cleanupConfirmed);formalEligible=$false;files=$files}
    if($MonsterProbe){
        $summary.schemaVersion=2;$summary.diagnosticKind=(Get-GcuMonsterScope -Gaming60:$Gaming60).kind;$summary.measurementCompleted=$false
        $summary.diagnosticUsable=($null -ne $Run.result.work -and $Run.result.work.diagnosticUsable -eq $true)
        $summary.stopReason=if($null -ne $Run.result.work){$Run.result.work.stopReason}else{$null}
    }
    if($FullMeasurement){$summary.schemaVersion=3;$summary.measurementKind=(Get-GcuFullCpuScope -Pl1 $(if($Gaming60){60}else{75})).kind}
    Write-GcuEvidenceFile (Join-Path $Run.path 'cpu-diagnostic.json') ([Text.Encoding]::UTF8.GetBytes(($summary|ConvertTo-Json -Depth 8)))
}

