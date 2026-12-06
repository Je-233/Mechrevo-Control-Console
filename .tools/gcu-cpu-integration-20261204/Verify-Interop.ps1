param([string]$CompleteManifest)
$ErrorActionPreference='Stop'
$workspace=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$caseRoot=Join-Path $PSScriptRoot ('interop-'+[Guid]::NewGuid().ToString('N'))
foreach($name in @('TEMP','TMP','APPDATA','LOCALAPPDATA','USERPROFILE','DOTNET_CLI_HOME','XDG_CACHE_HOME','XDG_CONFIG_HOME')){
    $path=Join-Path $caseRoot ('runtime/'+$name);[void][IO.Directory]::CreateDirectory($path);[Environment]::SetEnvironmentVariable($name,$path,'Process')
}
$env:PSModuleAnalysisCachePath=Join-Path $caseRoot 'runtime/module.cache'
$env:POWERSHELL_TELEMETRY_OPTOUT='1';$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$tool=Join-Path $workspace '.tools/gcu-pl1-control'
. (Join-Path $tool 'TestSupport.ps1')
. (Join-Path $tool 'CpuPackage.ps1')
. (Join-Path $tool 'FieldSession.ps1')
. (Join-Path $tool 'CpuWork.ps1')
. (Join-Path $tool 'IdentityTestSupport.ps1')
. (Join-Path $tool 'ProtocolTestSupport.ps1')
$script:GcuEvidenceWorkspace=Join-Path $caseRoot 'workspace'
$script:GcuEvidenceResults=Join-Path $script:GcuEvidenceWorkspace '.tools/gcu-pl1-control/results'
$script:GcuCpuPackageRoot=Join-Path $script:GcuEvidenceWorkspace '.tools/gcu-pl1-control/packages'
[void][IO.Directory]::CreateDirectory($script:GcuEvidenceWorkspace)
$syntheticInput=Join-Path $script:GcuEvidenceWorkspace 'synthetic.dll'
[IO.File]::WriteAllText($syntheticInput,'not executable')
function Get-GcuCpuPackageFiles { [pscustomobject]@{path='synthetic.dll';sha256=(Get-FileHash -LiteralPath $syntheticInput).Hash} }
$null=[Reflection.Assembly]::LoadFrom((Join-Path $workspace '.build/gci/bin/PerformanceTuner.Core/Release/net10.0/PerformanceTuner.Core.dll'))
function Read-History { [PerformanceTuner.Core.GcuDiagnosticHistory]::CheckAsync($script:GcuEvidenceWorkspace,[Threading.CancellationToken]::None).GetAwaiter().GetResult() }
Check 'production PS cancelled worker evidence is accepted by Core history' {
    $package=New-GcuCpuPackage
    $f=Identity-Fake;$transport=Fake-Transport;$own=@{tuple=$null}
    $transport.OwnEndpoint={if($null -eq $own.tuple){$own.tuple=Own-Connection $f};$own.tuple}
    $files=@{ReadSnapshot={Snapshot $script:peer.pl1};ReadFirmware={@{values=@($script:peer.pl1,80,165);closed=$true}}}
    $reply=Invoke-GcuPreparedCpuPackage $package.packageId $package.sha256 -CheckHistory {Assert ($null -eq (Read-History))} -Execute {
        param($prepared,$hash)
        $run=Invoke-GcuFieldSession -RunId ([Guid]$prepared.packageId) -ConnectionBoundary $f.boundary -Transport $transport -Files $files -CpuWork {
            param($session,$run,$accept,$previous)
            $worker=New-GcuCpuWorker $run $syntheticInput $hash (Join-Path $run.path '000003-Applied.json') field_diagnostic
            $worker.Start={param($w)
                $claim=@{schemaVersion=1;runId=$w.request.runId;captureId=$w.request.captureId;requestSha256=$w.requestSha256}
                Write-GcuEvidenceFile (Join-Path $w.runPath 'cpu-worker-started.once') (Bytes ($claim|ConvertTo-Json))
                $result=@{schemaVersion=1;runId=$w.request.runId;captureId=$w.request.captureId;requestSha256=$w.requestSha256;packageSha256=$w.request.packageSha256;inputKind=$w.request.inputKind;measurementCompleted=$false;cancelled=$true;cleanupConfirmed=$true;cleanupErrors=@();errors=@();manifestPath=$null;manifestSha256=$null}
                Write-GcuEvidenceFile (Join-Path $w.runPath 'cpu-worker-result.json') (Bytes ($result|ConvertTo-Json))
            }
            $worker.Exited={$true};$worker.Stop={};$worker.Close={};$worker.Pause={}
            $worker.ReadResult={param($w)Read-GcuCpuWorkerResult (Join-Path $w.runPath 'cpu-worker-result.json') $w.request $w.requestSha256}
            Invoke-GcuCpuWork $worker -Pump {throw 'already exited'} -ObserveDuringWork $accept -Cancelled {$false}
        }
        Complete-GcuCpuDiagnostic $run $hash
        @{status=$run.result.status;path=$run.path}
    }
    Assert ($reply.status -eq 'cancelled')
    $problem=Read-History
    if($null -ne $problem){throw $problem}
    $completion=Join-Path $reply.runPath 'completion.json'
    $before=(Get-FileHash -LiteralPath $completion).Hash
    Assert ($null -eq (Read-History))
    Assert ((Get-FileHash -LiteralPath $completion).Hash -ceq $before)
}
Check 'production observation keeps excluded old PL1 while Core checks candidates' {
    $directory=Get-ChildItem -LiteralPath $script:GcuEvidenceResults -Directory|Select-Object -First 1
    $baseline=(Get-Content -LiteralPath (Join-Path $directory.FullName '000001-Baseline.json') -Raw|ConvertFrom-Json -Depth 60).value
    $applied=(Get-Content -LiteralPath (Join-Path $directory.FullName '000003-Applied.json') -Raw|ConvertFrom-Json -Depth 60).value
    $old=$applied.before|ConvertTo-Json|ConvertFrom-Json;$old.CPU_PL1=80
    $applied.observedStates=@($applied.observedStates)+@($old)
    $baselineDocument=[Text.Json.JsonDocument]::Parse(($baseline|ConvertTo-Json -Depth 60))
    $appliedDocument=[Text.Json.JsonDocument]::Parse(($applied|ConvertTo-Json -Depth 60))
    $method=[PerformanceTuner.Core.GcuDiagnosticHistory].GetMethod('ValidateStates',[Reflection.BindingFlags]'Static,NonPublic')
    try{$null=$method.Invoke($null,@($appliedDocument.RootElement,$baselineDocument.RootElement,[Nullable[int]]75))}
    finally{$baselineDocument.Dispose();$appliedDocument.Dispose()}
}
Check 'production PS complete manifest and worker are accepted by Core history' {
    if([string]::IsNullOrWhiteSpace($CompleteManifest)){
        $CompleteManifest=Get-ChildItem -LiteralPath (Join-Path $workspace '.test-data/gci') -Filter manifest-complete.json -File -Recurse|
            Sort-Object LastWriteTimeUtc -Descending|Select-Object -First 1 -ExpandProperty FullName
    }
    Assert (-not [string]::IsNullOrWhiteSpace($CompleteManifest))
    $template=Get-Content -LiteralPath $CompleteManifest -Raw
    $calibration=Join-Path $workspace '.build/gci/bin/CpuCalibration/Release/net10.0/CpuCalibration.dll'
    $package=New-GcuCpuPackage
    $f=Identity-Fake;$transport=Fake-Transport;$own=@{tuple=$null}
    $transport.OwnEndpoint={if($null -eq $own.tuple){$own.tuple=Own-Connection $f};$own.tuple}
    $files=@{ReadSnapshot={Snapshot $script:peer.pl1};ReadFirmware={@{values=@($script:peer.pl1,80,165);closed=$true}}}
    $reply=Invoke-GcuPreparedCpuPackage $package.packageId $package.sha256 -CheckHistory {Assert ($null -eq (Read-History))} -Execute {
        param($prepared,$hash)
        $run=Invoke-GcuFieldSession -RunId ([Guid]$prepared.packageId) -ConnectionBoundary $f.boundary -Transport $transport -Files $files -CpuWork {
            param($session,$run,$accept,$previous)
            $worker=New-GcuCpuWorker $run $syntheticInput $hash (Join-Path $run.path '000003-Applied.json') field_diagnostic
            $worker.Start={param($w)
                Write-GcuEvidenceFile (Join-Path $w.runPath 'cpu-worker-started.once') (Bytes ((@{schemaVersion=1;runId=$w.request.runId;captureId=$w.request.captureId;requestSha256=$w.requestSha256})|ConvertTo-Json))
                $manifest=$template|ConvertFrom-Json -Depth 60
                $manifest.captureTrace.captureId=$w.request.captureId
                $manifest.captureTrace.stageContext.runId=$w.request.runId
                $manifest.captureTrace.stageContext.diagnosticSource.runId=$w.request.runId
                $manifest.captureTrace.stageContext.diagnosticSource.evidenceRelativePath=$w.request.appliedPath
                $manifest.captureTrace.stageContext.diagnosticSource.evidenceSha256=$w.request.appliedSha256
                $manifestPath=Join-Path $script:GcuEvidenceWorkspace ('.tools/blender/results/blender-cpu-stage-'+([Guid]$w.request.captureId).ToString('N')+'/blender-open-data-manifest.json')
                [void][IO.Directory]::CreateDirectory((Split-Path $manifestPath))
                Write-GcuEvidenceFile $manifestPath (Bytes ($manifest|ConvertTo-Json -Depth 60))
                $result=@{schemaVersion=1;runId=$w.request.runId;captureId=$w.request.captureId;requestSha256=$w.requestSha256;packageSha256=$w.request.packageSha256;inputKind=$w.request.inputKind;measurementCompleted=$true;cancelled=$false;cleanupConfirmed=$true;cleanupErrors=@();errors=@();manifestPath=[IO.Path]::GetRelativePath($script:GcuEvidenceWorkspace,$manifestPath);manifestSha256=(Get-FileHash -LiteralPath $manifestPath).Hash}
                Write-GcuEvidenceFile (Join-Path $w.runPath 'cpu-worker-result.json') (Bytes ($result|ConvertTo-Json))
            }
            $worker.Exited={$true};$worker.Stop={};$worker.Close={};$worker.Pause={}
            $worker.ReadResult={param($w)Read-GcuCpuWorkerResult (Join-Path $w.runPath 'cpu-worker-result.json') $w.request $w.requestSha256 -Executable $calibration}
            Invoke-GcuCpuWork $worker -Pump {throw 'already exited'} -ObserveDuringWork $accept -Cancelled {$false}
        }
        Complete-GcuCpuDiagnostic $run $hash
        @{status=$run.result.status;path=$run.path}
    }
    Assert ($reply.status -eq 'diagnostic_completed')
    $summary=Get-Content -LiteralPath (Join-Path $reply.runPath 'cpu-diagnostic.json') -Raw|ConvertFrom-Json
    Assert ($summary.measurementCompleted -and $summary.cleanupConfirmed -and $summary.recovery -eq 'observed_original')
    $problem=Read-History
    if($null -ne $problem){throw $problem}
}
[pscustomobject]@{passed=$script:passed;failed=$script:failed;workspace=$script:GcuEvidenceWorkspace}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $caseRoot 'verification.json') -Encoding utf8NoBOM
Finish-Tests
