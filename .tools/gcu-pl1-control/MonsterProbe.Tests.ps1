. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'CpuPackage.ps1')
. (Join-Path $PSScriptRoot 'CpuWork.ps1')
$script:fixtureRoot=Join-Path $PSScriptRoot ('evidence/monster-probe-'+[Guid]::NewGuid().ToString('N'))
function New-ProbeFixture {
    $script:GcuEvidenceWorkspace=Join-Path $script:fixtureRoot ([Guid]::NewGuid().ToString('N'))
    $script:GcuCpuPackageRoot=Join-Path $script:GcuEvidenceWorkspace 'packages'
    $script:GcuEvidenceResults=Join-Path $script:GcuEvidenceWorkspace 'results'
    $script:GcuCpuAppBaselinePath=Join-Path $script:GcuEvidenceWorkspace 'app-input-baseline.json'
    $script:GcuMonsterBaselinePath=Join-Path $script:GcuEvidenceWorkspace 'monster-input-baseline.json'
    [void][IO.Directory]::CreateDirectory($script:GcuEvidenceWorkspace)
    [IO.File]::WriteAllText((Join-Path $script:GcuEvidenceWorkspace 'fixture.dll'),'not executable')
    $b=New-GcuCpuPackage -MonsterProbe
    $c=New-GcuCpuPackage -MonsterProbe
    [IO.File]::WriteAllText($script:GcuMonsterBaselinePath,(@{schemaVersion=1;packageId=$b.packageId;sha256=$b.sha256}|ConvertTo-Json))
    return @{baseline=$b;candidate=$c}
}
function Get-GcuCpuPackageFiles { [pscustomobject]@{path='fixture.dll';sha256=(Get-FileHash -LiteralPath (Join-Path $script:GcuEvidenceWorkspace 'fixture.dll')).Hash} }
Check 'probe prepare fixes one monster and local budgets without launch' {
    $f=New-ProbeFixture;$m=Get-Content -LiteralPath $f.candidate.path -Raw|ConvertFrom-Json
    Assert ($m.schemaVersion -eq 3 -and $m.scope.kind -ceq 'cpu_gaming75_monster_probe_v1')
    Assert ($m.scope.scenes.Count -eq 1 -and $m.scope.scenes[0] -ceq 'monster')
    Assert ($m.scope.outerSuites -eq 1 -and $m.scope.internalWarmups -eq 1 -and $m.scope.fullAttempts -eq 1)
    Assert ($m.scope.afterBeginMilliseconds -eq 5000 -and $m.scope.totalMilliseconds -eq 20000 -and $m.scope.energyIntervalMilliseconds -eq 250)
    Assert ($m.scope.maximumStartingTemperatureCelsius -eq 80 -and $m.scope.instantStopTemperatureCelsius -eq 95 -and $m.scope.sustainedTemperatureCelsius -eq 90 -and $m.scope.sustainedDurationMilliseconds -eq 10000)
    Assert (-not(Test-Path -LiteralPath (Join-Path (Split-Path $f.candidate.path) 'launch.once')))
}
Check 'probe and seven suite packages cannot exchange entry kinds' {
    $f=New-ProbeFixture;$old=New-GcuCpuPackage
    Assert-Rejected {Read-GcuPreparedCpuPackage $f.candidate.packageId $f.candidate.sha256}
    Assert-Rejected {Read-GcuPreparedCpuPackage $old.packageId $old.sha256 -MonsterProbe}
}
Check 'probe verification uses an independent baseline and leaves originals unchanged' {
    $f=New-ProbeFixture
    [IO.File]::WriteAllText($script:GcuCpuAppBaselinePath,'not the probe baseline')
    $old=Get-Content -LiteralPath $script:GcuCpuAppBaselinePath -Raw
    $r=Test-GcuCpuAppBaseline $f.candidate.packageId $f.candidate.sha256 -MonsterProbe
    Assert ($r.status -ceq 'verified' -and $r.baselinePackageId -ceq $f.baseline.packageId)
    Assert ((Get-Content -LiteralPath $script:GcuCpuAppBaselinePath -Raw) -ceq $old)
    Assert-Rejected {Test-GcuCpuAppBaseline $f.baseline.packageId $f.baseline.sha256 -MonsterProbe}
    [IO.File]::WriteAllText((Join-Path $script:GcuEvidenceWorkspace 'fixture.dll'),'changed')
    Assert-Rejected {Test-GcuCpuAppBaseline $f.candidate.packageId $f.candidate.sha256 -MonsterProbe}
}
Check 'changed probe scope is rejected before history or launch' {
    foreach($field in 'scenes','outerSuites','internalWarmups','fullAttempts','afterBeginMilliseconds','totalMilliseconds','energyIntervalMilliseconds','maximumStartingTemperatureCelsius','instantStopTemperatureCelsius','sustainedTemperatureCelsius','sustainedDurationMilliseconds'){
        $f=New-ProbeFixture;$m=Get-Content -LiteralPath $f.candidate.path -Raw|ConvertFrom-Json -Depth 20
        $m.scope.$field=if($field -eq 'scenes'){@('junkshop')}else{123}
        [IO.File]::WriteAllText($f.candidate.path,($m|ConvertTo-Json -Depth 20));$script:checked=$false
        Assert-Rejected {Invoke-GcuPreparedCpuPackage $f.candidate.packageId (Get-FileHash $f.candidate.path).Hash -MonsterProbe -CheckHistory {$script:checked=$true} -Execute {throw 'never'}}
        Assert (-not $script:checked -and -not(Test-Path -LiteralPath (Join-Path (Split-Path $f.candidate.path) 'launch.once')))
    }
}
Check 'probe history precedes launch and no second execution is allowed' {
    $f=New-ProbeFixture;$script:events=[Collections.Generic.List[string]]::new()
    $r=Invoke-GcuPreparedCpuPackage $f.candidate.packageId $f.candidate.sha256 -MonsterProbe -CheckHistory {$script:events.Add('history')} -Execute {param($p,$h)$script:events.Add($p.scope.kind);@{status='cancelled';path='fixture'}}
    Assert ($r.status -ceq 'cancelled' -and ($script:events -join ',') -ceq 'history,cpu_gaming75_monster_probe_v1')
    Assert-Rejected {Invoke-GcuPreparedCpuPackage $f.candidate.packageId $f.candidate.sha256 -MonsterProbe -CheckHistory {} -Execute {throw 'never'}}
}
. (Join-Path $PSScriptRoot 'Start-GcuMonsterProbe.ps1')
Check 'ordinary verify finishes before elevation and cancellation prevents elevation' {
    foreach($cancel in @($false,$true)){
        $script:events=[Collections.Generic.List[string]]::new();$script:cancel=$cancel;$id=[Guid]::NewGuid()
        $result=Invoke-GcuMonsterLaunch -Id $id -Hash ('A'*64) -Verify {param($i,$h)$script:events.Add('verify');@{status='verified';packageId=$i.ToString('D');sha256=$h}} -Cancelled {$script:events.Add('cancel-check');$script:cancel} -Elevate {$script:events.Add('elevate');'fake process'}
        Assert (($script:events -join ',') -ceq $(if($cancel){'verify,cancel-check'}else{'verify,cancel-check,elevate'}))
        Assert (($null -eq $result) -eq $cancel)
    }
}
Check 'verification failure and mismatched receipt never elevate' {
    foreach($verify in @({throw 'input mismatch'},{@{status='verified';packageId=[Guid]::NewGuid().ToString('D');sha256='A'*64}})){
        $script:elevated=$false
        Assert-Rejected {Invoke-GcuMonsterLaunch -Id ([Guid]::NewGuid()) -Hash ('A'*64) -Verify $verify -Cancelled {$false} -Elevate {$script:elevated=$true}}
        Assert (-not $script:elevated)
    }
}
Finish-Tests
