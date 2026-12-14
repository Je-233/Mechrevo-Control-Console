#Requires -Version 7.5
function Invoke-GcuCpuWork {
    param([Parameter(Mandatory)][hashtable]$Worker,[Parameter(Mandatory)][scriptblock]$Pump,
        [Parameter(Mandatory)][scriptblock]$ObserveDuringWork,[Parameter(Mandatory)][scriptblock]$Cancelled)
    foreach($name in @('Start','Exited','Stop','ReadResult','Close','Pause')){
        if($Worker[$name] -isnot [scriptblock]){throw 'Missing CPU worker boundary.'}
    }
    $out=[pscustomobject]@{started=$false;settled=$false;cleanupConfirmed=$false;measurementCompleted=$false;cancelled=$false;errors=[Collections.Generic.List[string]]::new();workerResult=$null}
    $state=@{stop=$false;canPump=$true}
    function Stop-Work {
        if(-not $state.stop){$state.stop=$true;try{& $Worker.Stop $Worker|Out-Null}catch{$out.errors.Add('worker:stop_failed')}}
    }
    try {
        $out.started=$true
        try{& $Worker.Start $Worker|Out-Null}
        catch{$out.errors.Add('worker:start_failed');Stop-Work}
        while(-not (& $Worker.Exited $Worker)){
            try {if(& $Cancelled){$out.cancelled=$true;Stop-Work}}
            catch {$out.errors.Add('worker:cancel_read_failed');Stop-Work}
            if($state.canPump){
                try {
                    & $Pump | ForEach-Object {if(-not (& $ObserveDuringWork $_)){Stop-Work}}
                }catch{$state.canPump=$false;$out.errors.Add('worker:observation_failed');Stop-Work}
            }else{& $Worker.Pause $Worker|Out-Null}
        }
        $out.settled=$true
        $result=& $Worker.ReadResult $Worker
        foreach($name in @('cleanupConfirmed','measurementCompleted','cancelled')){
            if($result.$name -isnot [bool]){throw 'Invalid CPU worker result.'}
        }
        $out.cleanupConfirmed=$result.cleanupConfirmed
        $out.measurementCompleted=$result.measurementCompleted -and -not $state.stop -and $out.errors.Count -eq 0
        $out.cancelled=$out.cancelled -or $result.cancelled
        foreach($errorCode in @($result.errors)+@($result.cleanupErrors)){
            if($null -ne $errorCode){$out.errors.Add([string]$errorCode)}
        }
        $out.workerResult=$result.workerResult
        if($result.schemaVersion -eq 2){
            $out|Add-Member -NotePropertyName diagnosticUsable -NotePropertyValue $result.diagnosticUsable
            $out|Add-Member -NotePropertyName stopReason -NotePropertyValue $result.stopReason
        }
    }catch{
        $out.errors.Add('worker:unconfirmed')
        Stop-Work
    }finally{
        try {& $Worker.Close $Worker|Out-Null}catch{$out.errors.Add('worker:close_failed')}
    }
    return $out
}

function Read-GcuCpuWorkerResult {
    param([Parameter(Mandatory)][string]$Path,[Parameter(Mandatory)]$Request,[Parameter(Mandatory)][string]$RequestSha256,
        [string]$Executable)
    Assert-GcuEvidencePath $Path
    $bytes=[IO.File]::ReadAllBytes($Path)
    $value=[Text.Encoding]::UTF8.GetString($bytes)|ConvertFrom-Json -Depth 60 -DateKind String
    $probe=$Request.schemaVersion -eq 2
    $full=$Request.schemaVersion -eq 3
    $version=if($full){3}elseif($probe){2}else{1}
    if($value.schemaVersion -ne $version -or $value.runId -cne $Request.runId -or $value.captureId -cne $Request.captureId -or $value.requestSha256 -cne $RequestSha256 -or
        $value.packageSha256 -cne $Request.packageSha256 -or $value.inputKind -cne $Request.inputKind){throw 'CPU result identity mismatch.'}
    if($probe -and ($Request.diagnosticKind -cnotin @('cpu_gaming75_monster_probe_v1','cpu_gaming60_monster_probe_v1') -or $value.diagnosticKind -cne $Request.diagnosticKind -or $value.diagnosticUsable -isnot [bool] -or $value.measurementCompleted -ne $false)){throw 'Monster result identity or score invalid.'}
    if($full -and ($Request.measurementKind -cnotin @('cpu_gaming60_4w3s_v1','cpu_gaming75_4w3s_v1') -or $value.measurementKind -cne $Request.measurementKind)){throw 'Full CPU result kind mismatch.'}
    foreach($name in @('measurementCompleted','cancelled','cleanupConfirmed')){if($value.$name -isnot [bool]){throw 'Invalid CPU result flag.'}}
    foreach($name in @('errors','cleanupErrors')){
        if($null -eq $value.$name){throw 'Missing CPU errors.'}
        foreach($item in $value.$name){if($item -isnot [string]){throw 'Invalid CPU error.'}}
    }
    if($value.cleanupConfirmed -and $value.cleanupErrors.Count){throw 'CPU cleanup contradicts errors.'}
    $manifestIdentityMismatch=$false
    try {
        if($null -ne $value.manifestPath){
            $manifest=[IO.Path]::GetFullPath($value.manifestPath,$script:GcuEvidenceWorkspace)
            $expected=Join-Path $script:GcuEvidenceWorkspace ('.tools/blender/results/blender-cpu-stage-'+([Guid]$Request.captureId).ToString('N')+'/blender-open-data-manifest.json')
            if(-not [StringComparer]::OrdinalIgnoreCase.Equals($manifest,$expected)){$manifestIdentityMismatch=$true;throw 'CPU manifest does not belong to capture.'}
            Assert-GcuEvidencePath $manifest
            if((Get-FileHash -LiteralPath $manifest).Hash -cne $value.manifestSha256){throw 'CPU manifest changed.'}
            if([string]::IsNullOrWhiteSpace($Executable)){$Executable=Get-GcuCpuCalibrationPath}
            $dotnet=Join-Path ([IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))) '.tools/dotnet/dotnet.exe'
            $flag=if($full){'--validate-gcu-full-cpu-manifest'}elseif($probe){'--validate-gcu-monster-probe-manifest'}else{'--validate-gcu-cpu-manifest'}
            $arguments=@($Executable,$flag,$manifest,$value.manifestSha256,$Request.runId,$Request.captureId,$Request.appliedPath,$Request.appliedSha256)
            if($probe -and $Request.diagnosticKind -ceq 'cpu_gaming60_monster_probe_v1'){$arguments+=@('--diagnostic-kind',$Request.diagnosticKind)}
            if($full){$arguments+=@('--measurement-kind',$Request.measurementKind)}
            $output=& $dotnet @arguments
            $validation=($output -join [Environment]::NewLine)|ConvertFrom-Json -Depth 8
            if($LASTEXITCODE -notin @(0,1) -or $validation.measurementCompleted -isnot [bool]){throw 'CPU manifest validation failed.'}
            $manifestIdentityMismatch=$validation.identityMatched -is [bool] -and -not $validation.identityMatched
            if($probe){
                if($validation.identityMatched -ne $true -or $validation.diagnosticValidated -ne $true -or $validation.diagnosticUsable -cne $value.diagnosticUsable -or $validation.stopReason -cne $value.stopReason){throw 'Monster manifest is not validated and associated.'}
            }elseif(-not $validation.measurementCompleted -or $validation.identityMatched -ne $true){throw 'CPU manifest is not complete and associated.'}
        }elseif($value.measurementCompleted -or ($probe -and $value.diagnosticUsable)){throw 'Completed CPU capture has no manifest.'}
    } catch {
        if($probe){throw}
        $value.measurementCompleted=$false
        $value.errors=@($value.errors)+@('worker:manifest_unconfirmed')
    }
    if($manifestIdentityMismatch){throw 'CPU manifest identity mismatch.'}
    if($value.cancelled -or $value.errors.Count){$value.measurementCompleted=$false}
    $value|Add-Member -NotePropertyName workerResult -NotePropertyValue ([pscustomobject]@{path=[IO.Path]::GetRelativePath($script:GcuEvidenceWorkspace,$Path);sha256=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))})
    return $value
}

function New-GcuCpuWorker {
    param([Parameter(Mandatory)]$Run,[Parameter(Mandatory)][string]$Executable,[Parameter(Mandatory)][string]$PackageSha256,
        [Parameter(Mandatory)][string]$AppliedPath,[Parameter(Mandatory)][ValidateSet('field_diagnostic','offline_simulation')][string]$InputKind,[switch]$MonsterProbe,[switch]$Gaming60,[switch]$FullMeasurement)
    if(($FullMeasurement -and $MonsterProbe) -or ($Gaming60 -and -not($MonsterProbe -or $FullMeasurement))){throw 'Select one CPU measurement type.'}
    Assert-GcuEvidenceRun $Run
    Assert-GcuEvidencePath $Executable
    Assert-GcuEvidencePath $AppliedPath
    $dotnet=Join-Path $script:GcuEvidenceWorkspace '.tools/dotnet/dotnet.exe';Assert-GcuEvidencePath $dotnet
    $capture=[Guid]::NewGuid()
    $request=[ordered]@{schemaVersion=1;runId=$Run.runId;captureId=$capture.ToString('D');parentPid=$PID;
        packageSha256=$PackageSha256;appliedPath=[IO.Path]::GetRelativePath($script:GcuEvidenceWorkspace,$AppliedPath);appliedSha256=(Get-FileHash -LiteralPath $AppliedPath).Hash;inputKind=$InputKind}
    if($MonsterProbe){$request.schemaVersion=2;$request.diagnosticKind=if($Gaming60){'cpu_gaming60_monster_probe_v1'}else{'cpu_gaming75_monster_probe_v1'}}
    if($FullMeasurement){$request.schemaVersion=3;$request.measurementKind=if($Gaming60){'cpu_gaming60_4w3s_v1'}else{'cpu_gaming75_4w3s_v1'}}
    $path=Join-Path $Run.path 'cpu-request.json'
    Write-GcuEvidenceFile $path ([Text.Encoding]::UTF8.GetBytes(($request|ConvertTo-Json -Depth 8)))
    $hash=(Get-FileHash -LiteralPath $path).Hash
    return @{
        request=$request;requestPath=$path;requestSha256=$hash;runPath=$Run.path;executable=$Executable;dotnet=$dotnet;process=$null;stopEvent=$null
        captureFlag=$(if($FullMeasurement){'--capture-gcu-full-cpu'}elseif($MonsterProbe){'--capture-gcu-monster-probe'}else{'--capture-gcu-gaming75'})
        Start={param($w)
            $created=$false
            $w.stopEvent=[Threading.EventWaitHandle]::new($false,[Threading.EventResetMode]::ManualReset,('Local\PerformanceTuner.GcuCpu.Stop.'+([Guid]$w.request.runId).ToString('N')),[ref]$created)
            if(-not $created){throw 'CPU stop event already exists.'}
            $w.process=Start-Process -FilePath $w.dotnet -ArgumentList @(('"'+$w.executable+'"'),$w.captureFlag,('"'+$w.requestPath+'"'),$w.requestSha256) -WorkingDirectory $w.runPath -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $w.runPath 'cpu-stdout.log') -RedirectStandardError (Join-Path $w.runPath 'cpu-stderr.log')
        }
        Exited={param($w)$w.process.Refresh();return $w.process.HasExited}
        Stop={param($w)if($null -ne $w.stopEvent){$null=$w.stopEvent.Set()}}
        ReadResult={param($w)
            if(-not $w.process.HasExited){throw 'CPU worker still active.'}
            $w.process.WaitForExit()
            Read-GcuCpuWorkerResult -Path (Join-Path $w.runPath 'cpu-worker-result.json') -Request $w.request -RequestSha256 $w.requestSha256 -Executable $w.executable
        }
        Close={param($w)if($null -ne $w.stopEvent){$w.stopEvent.Dispose()};if($null -ne $w.process){$w.process.Dispose()}}
        Pause={param($w)[Threading.Thread]::Sleep(100)}
    }
}

function Invoke-GcuCpuSessionWork {
    param($Session,$Run,[scriptblock]$ObserveDuringWork,$Previous,[string]$Executable,[string]$PackageSha256,[string]$InputKind,[switch]$MonsterProbe,[switch]$Gaming60,[switch]$FullMeasurement)
    $applied=Join-Path $Run.path '000003-Applied.json'
    try{$nativeWorker=New-GcuCpuWorker -Run $Run -Executable $Executable -PackageSha256 $PackageSha256 -AppliedPath $applied -InputKind $InputKind -MonsterProbe:$MonsterProbe -Gaming60:$Gaming60 -FullMeasurement:$FullMeasurement}
    catch{return [pscustomobject]@{started=$false;settled=$true;cleanupConfirmed=$true;measurementCompleted=$false;cancelled=$false;errors=@('worker:prepare_failed');workerResult=$null}}
    Invoke-GcuCpuWork -Worker $nativeWorker -ObserveDuringWork $ObserveDuringWork -Cancelled {Test-GcuRunCancellation $Run} -Pump {
        Receive-GcuSessionStep $Session | ForEach-Object {ConvertTo-GcuServiceObservation $_ $Previous}
    }
}


