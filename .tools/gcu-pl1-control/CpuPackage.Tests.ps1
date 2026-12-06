. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'RunEvidence.ps1')
$source=Join-Path $PSScriptRoot 'CpuPackage.ps1';if(Test-Path $source){. $source}
$script:productionCpuFiles=${function:Get-GcuCpuPackageFiles}
$script:GcuCpuPackageRoot=Join-Path $PSScriptRoot ('evidence/cpupackage-'+[Guid]::NewGuid().ToString('N'))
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
Check 'production collection rejects changed Blender runtime before history launch or execute' {
    $script:changedRuntime=$null
    $script:runtimePaths=@(
        '.build/cb/install/blender_cpu_check.dll','.build/cb/install/python313.dll','.build/cb/install/python3.dll',
        '.build/g60/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/PerformanceTuner.App.exe',
        '.build/g60/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/PerformanceTuner.CpuControl.Windows.exe',
        '.build/g60/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/PerformanceTuner.Core.dll',
        '.build/g60/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/hostfxr.dll',
        '.build/g60/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/resources.pri',
        '.build/g60/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/cpu-temperature/deps/IntelMSR.bin',
        '.build/cb/install/blender.shared/runtime.dll','.build/cb/install/5.2/python/lib/encodings/__init__.py',
        '.build/cb/install/5.2/scripts/modules/bpy/__init__.py','.build/cb/install/5.2/datafiles/colormanagement/config.ocio')
    function Get-GcuCpuPackageFiles { & $script:productionCpuFiles }
    function Get-GcuFieldPackageFiles {}
    function Get-GcuCpuCalibrationPath { Join-Path $script:GcuEvidenceWorkspace 'synthetic-calibration/calibration.dll' }
    function Get-Content { param($LiteralPath,[switch]$Raw)
        if($LiteralPath.EndsWith('asset-manifest.json')){return '{"files":[]}'}
        Microsoft.PowerShell.Management\Get-Content -LiteralPath $LiteralPath -Raw:$Raw
    }
    function Get-ChildItem { param($LiteralPath,[switch]$File,[switch]$Force)
        $relative=[IO.Path]::GetRelativePath($script:GcuEvidenceWorkspace,$LiteralPath).Replace('\','/')
        foreach($entry in $script:runtimePaths){
            if($entry.StartsWith($relative+'/',[StringComparison]::Ordinal)){
                $suffix=$entry.Substring($relative.Length+1);$part=$suffix.Split('/')[0]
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
    foreach($relative in $script:runtimePaths){
        $script:changedRuntime=$null;$p=Test-Package;$script:changedRuntime=$relative;$script:events=@()
        Assert-Rejected {Invoke-GcuPreparedCpuPackage $p.packageId $p.sha256 -CheckHistory {$script:events+='history'} -Execute {$script:events+='execute'}}
        Assert ($script:events.Count -eq 0 -and -not(Test-Path (Join-Path (Split-Path $p.path) 'launch.once')))
    }
}
Finish-Tests

