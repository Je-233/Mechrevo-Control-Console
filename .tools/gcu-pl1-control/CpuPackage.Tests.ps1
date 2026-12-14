. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'RunEvidence.ps1')
$source=Join-Path $PSScriptRoot 'CpuPackage.ps1';if(Test-Path $source){. $source}
$script:productionCpuFiles=${function:Get-GcuCpuPackageFiles}
$script:GcuCpuPackageRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot ('../gcu-launch-preflight-s4-20261208/ps/fixtures/cpupackage-'+[Guid]::NewGuid().ToString('N'))))
$script:fakeInput=Join-Path $script:GcuCpuPackageRoot 'synthetic.dll';[void][IO.Directory]::CreateDirectory($script:GcuCpuPackageRoot);[IO.File]::WriteAllText($script:fakeInput,'not executable')
function Get-GcuCpuPackageFiles { [pscustomobject]@{path=[IO.Path]::GetRelativePath($script:GcuEvidenceWorkspace,$script:fakeInput);sha256=(Get-FileHash $script:fakeInput).Hash} }
function Test-Package { New-GcuCpuPackage -PackageId ([Guid]::NewGuid()) }
Check 'prepare only freezes local inputs and declares CPU scope' {$p=Test-Package;$m=Get-Content $p.path -Raw|ConvertFrom-Json;Assert ($m.schemaVersion -eq 2 -and $m.scope.kind -eq 'cpu_gaming75_4w3s');Assert (-not(Test-Path (Join-Path (Split-Path $p.path) 'launch.once')))}
Check 'history block occurs before launch and execute' {
    $p=Test-Package;$script:executes=0
    Assert-Rejected {Invoke-GcuPreparedCpuPackage $p.packageId $p.sha256 -CheckHistory {throw 'unresolved'} -Execute {$script:executes++}}
    Assert ($script:executes -eq 0 -and -not(Test-Path (Join-Path (Split-Path $p.path) 'launch.once')))
}
Check 'runtime executes once after history and preserves failure' {
    $p=Test-Package;$script:events=[Collections.Generic.List[string]]::new()
    $r=Invoke-GcuPreparedCpuPackage $p.packageId $p.sha256 -CheckHistory {$script:events.Add('history')} -Execute {$script:events.Add('execute');throw 'private'}
    Assert ($r.status -eq 'launch_failed' -and ($script:events -join ',') -eq 'history,execute')
    Assert-Rejected {Invoke-GcuPreparedCpuPackage $p.packageId $p.sha256 -CheckHistory {} -Execute {}}
    Assert ((Get-Content (Join-Path (Split-Path $p.path) 'launch-completion.json') -Raw) -notmatch 'private')
}
Check 'old no load scope and changed input are rejected' {
    $p=Test-Package;$m=Get-Content $p.path -Raw|ConvertFrom-Json -Depth 20;$m.schemaVersion=1
    [IO.File]::WriteAllText($p.path,($m|ConvertTo-Json -Depth 20))
    Assert-Rejected {Invoke-GcuPreparedCpuPackage $p.packageId (Get-FileHash $p.path).Hash -CheckHistory {} -Execute {}}
    $p=Test-Package;[IO.File]::WriteAllText($script:fakeInput,'changed')
    Assert-Rejected {Invoke-GcuPreparedCpuPackage $p.packageId $p.sha256 -CheckHistory {} -Execute {}}
}
Check 'CPU CLI default only shows help' {
    $entry=Join-Path $PSScriptRoot 'Invoke-GcuCpuDiagnostic.ps1'
    $text=& (Join-Path $PSHOME 'pwsh.exe') -NoProfile -NonInteractive -File $entry 2>&1
    Assert ($LASTEXITCODE -eq 0 -and ($text -join '') -match 'Prepare')
}
Check 'CPU scope rejects a changed workload before history or launch' {
    foreach($field in @('applyPl1','warmups','load','openOfficialUi','formalEligible')){
        $p=Test-Package;$m=Get-Content $p.path -Raw|ConvertFrom-Json -Depth 20
        $m.scope.$field=if($m.scope.$field -is [bool]){-not $m.scope.$field}else{74}
        [IO.File]::WriteAllText($p.path,($m|ConvertTo-Json -Depth 20));$script:checked=$false
        Assert-Rejected {Invoke-GcuPreparedCpuPackage $p.packageId (Get-FileHash $p.path).Hash -CheckHistory {$script:checked=$true} -Execute {}}
        Assert (-not $script:checked -and -not(Test-Path (Join-Path (Split-Path $p.path) 'launch.once')))
    }
}
Check 'execute failures retain sanitized evidence and single use for CPU seven suites and 75W 60W monster' {
    foreach($scenario in @(
        @{monster=$false;gaming60=$false;kind='cpu_gaming75_4w3s'},
        @{monster=$true;gaming60=$false;kind='cpu_gaming75_monster_probe_v1'},
        @{monster=$true;gaming60=$true;kind='cpu_gaming60_monster_probe_v1'})){
        $p=New-GcuCpuPackage -PackageId ([Guid]::NewGuid()) -MonsterProbe:$scenario.monster -Gaming60:$scenario.gaming60
        $script:launchFailure=@{calls=0;record=$null;packageId=$null;kind=$null;sha256=$null}
        # Fake external boundaries so launch failures exercise real persistence without hardware.
        $r=Invoke-GcuPreparedCpuPackage $p.packageId $p.sha256 -MonsterProbe:$scenario.monster -Gaming60:$scenario.gaming60 -CheckHistory {} -Execute {
            param($package,$sha256)
            $script:launchFailure.calls++;$script:launchFailure.packageId=$package.packageId
            $script:launchFailure.kind=$package.scope.kind;$script:launchFailure.sha256=$sha256
            $privatePath=Join-Path $script:GcuCpuPackageRoot 'CPU_LAUNCH_FAKE_SECRET/credentials.txt'
            $exception=[InvalidOperationException]::new(('CPU_LAUNCH_FAKE_SECRET message '+$privatePath),[Exception]::new('CPU_LAUNCH_FAKE_SECRET inner'))
            $exception.Data['private']='CPU_LAUNCH_FAKE_SECRET data'
            $failure=[Management.Automation.ErrorRecord]::new($exception,'SyntheticLaunchFailure',[Management.Automation.ErrorCategory]::InvalidOperation,('CPU_LAUNCH_FAKE_SECRET target '+$privatePath))
            try {throw $failure} catch {$script:launchFailure.record=$_;throw}
        }
        if($null -eq $r.launchError){throw ('Execute exception missing launchError: '+$scenario.kind)}
        $savedJson=Get-Content -LiteralPath (Join-Path (Split-Path $p.path) 'launch-completion.json') -Raw
        $saved=$savedJson|ConvertFrom-Json -Depth 10
        if($null -eq $saved.launchError){throw ('Persisted Execute exception missing launchError: '+$scenario.kind)}
        $returnedJson=$r|ConvertTo-Json -Depth 10 -Compress
        $returned=$returnedJson|ConvertFrom-Json -Depth 10
        Assert ($script:launchFailure.calls -eq 1 -and $script:launchFailure.packageId -ceq $p.packageId)
        Assert ($script:launchFailure.kind -ceq $scenario.kind -and $script:launchFailure.sha256 -ceq $p.sha256)
        Assert ($null -ne $script:launchFailure.record)
        foreach($record in @($returned,$saved)){
            Assert ($record.status -ceq 'launch_failed' -and $null -eq $record.runPath -and $record.packageId -ceq $p.packageId)
            Assert (($record.PSObject.Properties.Name|Sort-Object) -join ',' -ceq 'launchError,packageId,runPath,status')
            $detail=$record.launchError
            Assert (($detail.PSObject.Properties.Name|Sort-Object) -join ',' -ceq 'category,exceptionType,lineNumber,scriptFile,stage')
            Assert ($detail.stage -ceq 'execute' -and $detail.category -ceq 'launch_failed')
            Assert ($detail.exceptionType -ceq $script:launchFailure.record.Exception.GetType().FullName)
            Assert ($detail.scriptFile -ceq 'CpuPackage.Tests.ps1')
            Assert (($detail.lineNumber -is [int] -or $detail.lineNumber -is [long]) -and $detail.lineNumber -gt 0 -and $detail.lineNumber -eq $script:launchFailure.record.InvocationInfo.ScriptLineNumber)
        }
        Assert ($returnedJson -ceq ($saved|ConvertTo-Json -Depth 10 -Compress))
        foreach($json in @($returnedJson,$savedJson)){
            foreach($privateValue in @('CPU_LAUNCH_FAKE_SECRET',$PSCommandPath,$script:GcuCpuPackageRoot)){
                Assert (-not $json.Contains($privateValue) -and -not $json.Contains(($privateValue|ConvertTo-Json -Compress).Trim('"')))
            }
        }
        $dir=Split-Path $p.path
        $paths=@($p.path,(Join-Path $dir 'launch.once'),(Join-Path $dir 'launch-completion.json'))
        $before=@(foreach($path in $paths){[Convert]::ToBase64String([IO.File]::ReadAllBytes($path))})
        $script:retryEvents=[Collections.Generic.List[string]]::new()
        Assert-Rejected {
            Invoke-GcuPreparedCpuPackage $p.packageId $p.sha256 -MonsterProbe:$scenario.monster -Gaming60:$scenario.gaming60 -CheckHistory {$script:retryEvents.Add('history')} -Execute {
                $script:retryEvents.Add('execute');@{status='diagnostic_completed';path='fake-retry'}
            }
        }
        Assert ($script:launchFailure.calls -eq 1 -and $script:retryEvents.Count -eq 0)
        for($i=0;$i -lt $paths.Count;$i++){
            Assert ([Convert]::ToBase64String([IO.File]::ReadAllBytes($paths[$i])) -ceq $before[$i])
        }
    }
}
Check 'successful execution preserves reply shape without launchError' {
    $p=Test-Package;$script:fakeSuccessfulRunPath=Join-Path (Split-Path $p.path) 'fake-run'
    $r=Invoke-GcuPreparedCpuPackage $p.packageId $p.sha256 -CheckHistory {} -Execute {
        @{status='diagnostic_completed';path=$script:fakeSuccessfulRunPath}
    }
    $saved=Get-Content -LiteralPath (Join-Path (Split-Path $p.path) 'launch-completion.json') -Raw|ConvertFrom-Json
    foreach($record in @($r,$saved)){
        Assert ($record.PSObject.Properties.Name -cnotcontains 'launchError')
        Assert (($record.PSObject.Properties.Name|Sort-Object) -join ',' -ceq 'packageId,runPath,status')
        Assert ($record.packageId -ceq $p.packageId -and $record.status -ceq 'diagnostic_completed' -and $record.runPath -ceq $script:fakeSuccessfulRunPath)
    }
    Assert (($r|ConvertTo-Json -Compress) -ceq ($saved|ConvertTo-Json -Compress))
    Assert (-not(Test-Path -LiteralPath $script:fakeSuccessfulRunPath))
}
. (Join-Path $PSScriptRoot 'ConnectionIdentity.ps1')
. (Join-Path $PSScriptRoot 'IdentityTestSupport.ps1')
Check 'real preflight rejection persists the sixth sanitized field in reply and completion' {
    $p=Test-Package;$f=Identity-Fake;$f.boundary.ReadProcessStart={throw 'CPU_PREFLIGHT_FAKE_SECRET C:\private\credentials.txt password'}
    $r=Invoke-GcuPreparedCpuPackage $p.packageId $p.sha256 -CheckHistory {} -Execute {New-GcuConnectionContext $f.boundary}
    $savedJson=Get-Content -LiteralPath (Join-Path (Split-Path $p.path) 'launch-completion.json') -Raw
    $saved=$savedJson|ConvertFrom-Json
    Assert ($f.state.secrets -eq 0)
    foreach($record in @($r,$saved)){
        $detail=[pscustomobject]$record.launchError
        Assert (($detail.PSObject.Properties.Name|Sort-Object) -join ',' -ceq 'category,exceptionType,lineNumber,preflightCode,scriptFile,stage')
        Assert ($record.status -ceq 'launch_failed' -and $null -eq $record.runPath -and $record.packageId -ceq $p.packageId)
        Assert ($detail.preflightCode -ceq 'process_instance_unavailable' -and $detail.stage -ceq 'execute' -and $detail.category -ceq 'launch_failed')
        Assert ($detail.exceptionType -ceq 'System.Management.Automation.RuntimeException' -and $detail.scriptFile -ceq 'ConnectionIdentity.ps1' -and $detail.lineNumber -gt 0)
    }
    $returnedJson=$r|ConvertTo-Json -Depth 10 -Compress
    Assert ($returnedJson -ceq ($saved|ConvertTo-Json -Depth 10 -Compress))
    foreach($json in @($returnedJson,$savedJson)){
        Assert ($json -notmatch 'CPU_PREFLIGHT_FAKE_SECRET|credentials|password|never-log-password|fake-user')
        Assert (-not $json.Contains($script:GcuCpuPackageRoot) -and -not $json.Contains(($script:GcuCpuPackageRoot|ConvertTo-Json -Compress).Trim('"')))
    }
}
Check 'all eleven exact whitelist exception codes persist without private exception data' {
    foreach($code in @('requires_admin','source_mismatch','service_unavailable','official_ui_open','client_conflict','branch_mismatch',
        'process_instance_unavailable','process_instance_changed','query_failed','query_unconfirmed','unexpected_error')){
        $p=Test-Package
        $r=Invoke-GcuPreparedCpuPackage $p.packageId $p.sha256 -CheckHistory {} -Execute {
            $ex=[Management.Automation.RuntimeException]::new('CPU_PREFLIGHT_FAKE_SECRET message C:\private\credentials.txt')
            $ex.Data['GcuPreflightCode']=$code;$ex.Data['private']='CPU_PREFLIGHT_FAKE_SECRET password';throw $ex
        }
        $savedJson=Get-Content -LiteralPath (Join-Path (Split-Path $p.path) 'launch-completion.json') -Raw
        $saved=$savedJson|ConvertFrom-Json
        foreach($record in @($r,$saved)){
            $detail=[pscustomobject]$record.launchError
            Assert (($detail.PSObject.Properties.Name|Sort-Object) -join ',' -ceq 'category,exceptionType,lineNumber,preflightCode,scriptFile,stage')
            Assert ($detail.preflightCode -ceq $code -and $detail.exceptionType -ceq 'System.Management.Automation.RuntimeException')
            Assert ($detail.stage -ceq 'execute' -and $detail.category -ceq 'launch_failed' -and $detail.scriptFile -ceq 'CpuPackage.Tests.ps1' -and $detail.lineNumber -gt 0)
        }
        $returnedJson=$r|ConvertTo-Json -Depth 10 -Compress
        Assert ($returnedJson -ceq ($saved|ConvertTo-Json -Depth 10 -Compress))
        Assert (($returnedJson+$savedJson) -notmatch 'CPU_PREFLIGHT_FAKE_SECRET|credentials|password|private')
    }
}
Check 'non whitelist sensitive wrong case and non string exception codes are omitted' {
    foreach($candidate in @('CPU_PREFLIGHT_FAKE_SECRET C:\private\credentials.txt','OFFICIAL_UI_OPEN','official_ui_open ',"official_ui_open`n",'',42,@('official_ui_open'),$null)){
        $p=Test-Package
        $r=Invoke-GcuPreparedCpuPackage $p.packageId $p.sha256 -CheckHistory {} -Execute {
            $ex=[Management.Automation.RuntimeException]::new('CPU_PREFLIGHT_FAKE_SECRET message')
            $ex.Data['GcuPreflightCode']=$candidate;throw $ex
        }
        $savedJson=Get-Content -LiteralPath (Join-Path (Split-Path $p.path) 'launch-completion.json') -Raw
        $saved=$savedJson|ConvertFrom-Json
        foreach($record in @($r,$saved)){
            $detail=[pscustomobject]$record.launchError
            Assert (($detail.PSObject.Properties.Name|Sort-Object) -join ',' -ceq 'category,exceptionType,lineNumber,scriptFile,stage')
        }
        $returnedJson=$r|ConvertTo-Json -Depth 10 -Compress
        Assert ($returnedJson -ceq ($saved|ConvertTo-Json -Depth 10 -Compress))
        Assert (($returnedJson+$savedJson) -notmatch 'CPU_PREFLIGHT_FAKE_SECRET|credentials|preflightCode|OFFICIAL_UI_OPEN|official_ui_open')
    }
}
Check 'production collection rejects changed Blender runtime before history launch or execute' {
    $script:changedRuntime=$null
    $script:runtimePaths=@(
        '.build/cb/install/blender_cpu_check.dll','.build/cb/install/python313.dll','.build/cb/install/python3.dll',
        '.build/pf/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/PerformanceTuner.App.exe',
        '.build/pf/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/PerformanceTuner.CpuControl.Windows.exe',
        '.build/pf/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/PerformanceTuner.Core.dll',
        '.build/pf/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/hostfxr.dll',
        '.build/pf/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/resources.pri',
        '.build/pf/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/cpu-temperature/deps/IntelMSR.bin',
        '.build/cb/install/blender.shared/runtime.dll','.build/cb/install/5.2/python/lib/encodings/__init__.py',
        '.build/cb/install/5.2/scripts/modules/bpy/__init__.py','.build/cb/install/5.2/datafiles/colormanagement/config.ocio')
    $script:fullRuntimePaths=@(
        '.tools/dotnet/host/fxr/10.0.15/hostfxr.dll',
        '.tools/dotnet/shared/Microsoft.NETCore.App/10.0.15/System.Private.CoreLib.dll')
    function Get-GcuCpuPackageFiles { param([switch]$FullMeasurement) & $script:productionCpuFiles -FullMeasurement:$FullMeasurement }
    function Get-GcuFieldPackageFiles {}
    function Get-GcuCpuCalibrationPath { Join-Path $script:GcuEvidenceWorkspace 'synthetic-calibration/calibration.dll' }
    function Get-Content { param($LiteralPath,[switch]$Raw)
        if($LiteralPath.EndsWith('asset-manifest.json')){return '{"files":[]}'}
        Microsoft.PowerShell.Management\Get-Content -LiteralPath $LiteralPath -Raw:$Raw
    }
    function Get-ChildItem { param($LiteralPath,[switch]$File,[switch]$Force,[switch]$Recurse)
        $relative=[IO.Path]::GetRelativePath($script:GcuEvidenceWorkspace,$LiteralPath).Replace('\','/')
        foreach($entry in @($script:runtimePaths+$script:fullRuntimePaths)){
            if($entry.StartsWith($relative+'/',[StringComparison]::Ordinal)){
                $suffix=$entry.Substring($relative.Length+1);$part=$suffix.Split('/')[0]
                if($Recurse -and $File){
                    [pscustomobject]@{FullName=(Join-Path $script:GcuEvidenceWorkspace $entry);Name=[IO.Path]::GetFileName($entry);Extension=[IO.Path]::GetExtension($entry);PSIsContainer=$false}
                    continue
                }
                if($File -and $suffix.Contains('/')){continue}
                [pscustomobject]@{FullName=(Join-Path $LiteralPath $part);Name=$part;Extension=[IO.Path]::GetExtension($part);PSIsContainer=$suffix.Contains('/')}
            }
        }
    }
    function Get-FileHash { param($LiteralPath)
        if($LiteralPath.StartsWith($script:GcuCpuPackageRoot,[StringComparison]::OrdinalIgnoreCase)){
            return Microsoft.PowerShell.Utility\Get-FileHash -LiteralPath $LiteralPath
        }
        $relative=[IO.Path]::GetRelativePath($script:GcuEvidenceWorkspace,$LiteralPath).Replace('\','/')
        [pscustomobject]@{Hash=$(if($relative -ceq $script:changedRuntime){'B'*64}else{'A'*64})}
    }
    $listed=@(Get-GcuCpuPackageFiles).path.Replace('\','/')
    foreach($relative in $script:runtimePaths){if($listed -cnotcontains $relative){throw "Production list omits $relative"}}
    $fullListed=@(Get-GcuCpuPackageFiles -FullMeasurement).path.Replace('\','/')
    foreach($relative in @($script:runtimePaths+$script:fullRuntimePaths)){if($fullListed -cnotcontains $relative){throw "Full production list omits $relative"}}
    foreach($relative in $script:fullRuntimePaths){if($listed -ccontains $relative){throw "Legacy production list unexpectedly includes $relative"}}
    foreach($relative in $script:runtimePaths){
        $script:changedRuntime=$null;$p=Test-Package;$script:changedRuntime=$relative;$script:events=@()
        Assert-Rejected {Invoke-GcuPreparedCpuPackage $p.packageId $p.sha256 -CheckHistory {$script:events+='history'} -Execute {$script:events+='execute'}}
        Assert ($script:events.Count -eq 0 -and -not(Test-Path (Join-Path (Split-Path $p.path) 'launch.once')))
    }
    foreach($relative in @($script:runtimePaths+$script:fullRuntimePaths)){
        $script:changedRuntime=$null;$p=New-GcuCpuPackage -FullMeasurement;$script:changedRuntime=$relative;$script:events=@()
        Assert-Rejected {Invoke-GcuPreparedCpuPackage $p.packageId $p.sha256 -FullMeasurement -CheckHistory {$script:events+='history'} -Execute {$script:events+='execute'}}
        Assert ($script:events.Count -eq 0 -and -not(Test-Path (Join-Path (Split-Path $p.path) 'launch.once')))
    }
}
Finish-Tests

