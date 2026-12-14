. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'CpuPackage.ps1')
$script:fixtureRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot ('../gcu-full-cpu-implementation-20261211/fixtures/package-'+[Guid]::NewGuid().ToString('N'))))
function Get-GcuCpuPackageFiles {
    param([switch]$FullMeasurement)
    [pscustomobject]@{path='input.dll';sha256=(Get-FileHash -LiteralPath (Join-Path $script:GcuEvidenceWorkspace 'input.dll')).Hash}
}
function New-FullFixture([int]$Power=60) {
    $script:GcuEvidenceWorkspace=Join-Path $script:fixtureRoot ([Guid]::NewGuid().ToString('N'))
    $script:GcuCpuPackageRoot=Join-Path $script:GcuEvidenceWorkspace 'packages'
    $script:GcuEvidenceResults=Join-Path $script:GcuEvidenceWorkspace 'results'
    $script:GcuFull60BaselinePath=Join-Path $script:GcuEvidenceWorkspace 'full60-input-baseline.json'
    $script:GcuFull75BaselinePath=Join-Path $script:GcuEvidenceWorkspace 'full75-input-baseline.json'
    [void][IO.Directory]::CreateDirectory($script:GcuEvidenceWorkspace)
    [IO.File]::WriteAllText((Join-Path $script:GcuEvidenceWorkspace 'input.dll'),'fixture input only')
    $baseline=New-GcuCpuPackage -FullMeasurement -Gaming60:($Power -eq 60)
    $candidate=New-GcuCpuPackage -FullMeasurement -Gaming60:($Power -eq 60)
    $pointer=if($Power -eq 60){$script:GcuFull60BaselinePath}else{$script:GcuFull75BaselinePath}
    [IO.File]::WriteAllText($pointer,(@{schemaVersion=1;packageId=$baseline.packageId;sha256=$baseline.sha256}|ConvertTo-Json))
    return @{baseline=$baseline;candidate=$candidate;power=$Power;pointer=$pointer}
}
function Verify-Full($f) { Test-GcuCpuAppBaseline $f.candidate.packageId $f.candidate.sha256 -FullMeasurement -Gaming60:($f.power -eq 60) }
function Change-Full($f,[scriptblock]$Change) {
    $p=Get-Content -LiteralPath $f.candidate.path -Raw|ConvertFrom-Json -Depth 20
    & $Change $p
    [IO.File]::WriteAllText($f.candidate.path,($p|ConvertTo-Json -Depth 20))
    $f.candidate.sha256=(Get-FileHash -LiteralPath $f.candidate.path).Hash
}
Check 'both fixed full kinds prepare and verify without launching or falling back to legacy pointers' {
    foreach($power in 60,75){
        $f=New-FullFixture $power
        $p=Read-GcuPreparedCpuPackage $f.candidate.packageId $f.candidate.sha256 -FullMeasurement -Gaming60:($power -eq 60)
        Assert ($p.schemaVersion -eq 4 -and $p.scope.kind -ceq "cpu_gaming${power}_4w3s_v1" -and $p.scope.applyPl1 -eq $power)
        Assert (($p.scope.scenes -join ',') -ceq 'monster,junkshop,classroom' -and $p.scope.warmups -eq 4 -and $p.scope.scoring -eq 3)
        Assert ((Verify-Full $f).status -ceq 'verified')
        Assert (-not(Test-Path -LiteralPath $script:GcuEvidenceResults))
        Assert (@(Get-ChildItem -LiteralPath $script:GcuCpuPackageRoot -Filter 'launch*' -Recurse).Count -eq 0)
        Assert-Rejected {Read-GcuPreparedCpuPackage $f.candidate.packageId $f.candidate.sha256}
        Assert-Rejected {Read-GcuPreparedCpuPackage $f.candidate.packageId $f.candidate.sha256 -MonsterProbe -Gaming60:($power -eq 60)}
    }
}
Check 'full type switches cannot combine with monster or bare gaming60' {
    Assert-Rejected {New-GcuCpuPackage -FullMeasurement -MonsterProbe}
    Assert-Rejected {New-GcuCpuPackage -Gaming60}
}
Check 'scope runtime ordered inputs and current bytes are bound' {
    foreach($change in @({param($p)$p.scope.applyPl1=75},{param($p)$p.scope|Add-Member noteproperty extra 1},
        {param($p)$p.scope.kind='cpu_gaming75_4w3s'}, {param($p)$p.scope.scenes=@('monster')},
        {param($p)$p.runtime.framework='different'},{param($p)$p.files[0].sha256='A'*64})){
        $f=New-FullFixture;Change-Full $f $change;Assert-Rejected {Verify-Full $f}
    }
    $f=New-FullFixture;[IO.File]::AppendAllText((Join-Path $script:GcuEvidenceWorkspace 'input.dll'),'changed')
    Assert-Rejected {Verify-Full $f}
}
Check 'baseline is separate and cannot be candidate or other power' {
    $f=New-FullFixture
    Assert-Rejected {Test-GcuCpuAppBaseline $f.baseline.packageId $f.baseline.sha256 -FullMeasurement -Gaming60}
    [IO.File]::WriteAllText($f.pointer,(@{schemaVersion=1;packageId=$f.candidate.packageId;sha256=$f.candidate.sha256}|ConvertTo-Json))
    Assert-Rejected {Verify-Full $f}
    $f=New-FullFixture; $other=New-GcuCpuPackage -FullMeasurement
    [IO.File]::WriteAllText($f.pointer,(@{schemaVersion=1;packageId=$other.packageId;sha256=$other.sha256}|ConvertTo-Json))
    Assert-Rejected {Verify-Full $f}
}
Check 'scope and runtime JSON property order does not affect verification' {
    $f=New-FullFixture
    Change-Full $f {param($p) foreach($name in 'scope','runtime'){
        $reordered=[ordered]@{};$keys=@($p.$name.PSObject.Properties.Name);[array]::Reverse($keys)
        foreach($key in $keys){$reordered[$key]=$p.$name.$key};$p.$name=[pscustomobject]$reordered
    }}
    Assert ((Verify-Full $f).status -ceq 'verified')
}
Finish-Tests
