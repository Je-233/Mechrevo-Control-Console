. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'CpuPackage.ps1')
$script:fixtureRoot=Join-Path $PSScriptRoot ('evidence/cpu-baseline-'+[Guid]::NewGuid().ToString('N'))
function New-BaselineFixture {
    $script:GcuEvidenceWorkspace=Join-Path $script:fixtureRoot ([Guid]::NewGuid().ToString('N'))
    $script:GcuCpuPackageRoot=Join-Path $script:GcuEvidenceWorkspace 'packages'
    $script:GcuEvidenceResults=Join-Path $script:GcuEvidenceWorkspace 'results'
    $script:GcuCpuAppBaselinePath=Join-Path $script:GcuEvidenceWorkspace 'app-input-baseline.json'
    [void][IO.Directory]::CreateDirectory($script:GcuEvidenceWorkspace)
    [IO.File]::WriteAllText((Join-Path $script:GcuEvidenceWorkspace 'input-a.dll'),'fixture only A')
    [IO.File]::WriteAllText((Join-Path $script:GcuEvidenceWorkspace 'input-b.dll'),'fixture only B')
    $baseline=New-GcuCpuPackage
    $candidate=New-GcuCpuPackage
    [IO.File]::WriteAllText($script:GcuCpuAppBaselinePath,(@{schemaVersion=1;packageId=$baseline.packageId;sha256=$baseline.sha256}|ConvertTo-Json))
    $script:collections=0
    return @{baseline=$baseline;candidate=$candidate}
}
function Get-GcuCpuPackageFiles {
    $script:collections++
    foreach($name in 'input-a.dll','input-b.dll'){
        [pscustomobject]@{path=$name;sha256=(Get-FileHash -LiteralPath (Join-Path $script:GcuEvidenceWorkspace $name)).Hash}
    }
}
function Rewrite-Candidate($Fixture,[scriptblock]$Change) {
    $value=Get-Content -LiteralPath $Fixture.candidate.path -Raw|ConvertFrom-Json -Depth 20
    & $Change $value
    [IO.File]::WriteAllText($Fixture.candidate.path,($value|ConvertTo-Json -Depth 20))
    $Fixture.candidate.sha256=(Get-FileHash -LiteralPath $Fixture.candidate.path).Hash
}
Check 'matching inputs produce a bound receipt without any launch result or baseline write' {
    $f=New-BaselineFixture
    $before=@(Get-ChildItem -LiteralPath $script:GcuEvidenceWorkspace -File -Recurse|ForEach-Object { $_.FullName+':'+(Get-FileHash -LiteralPath $_.FullName).Hash })
    $r=Test-GcuCpuAppBaseline $f.candidate.packageId $f.candidate.sha256
    Assert ($r.schemaVersion -eq 1 -and $r.status -ceq 'verified' -and $r.executed -eq $false)
    Assert ($r.packageId -ceq $f.candidate.packageId -and $r.sha256 -ceq $f.candidate.sha256)
    Assert ($r.baselinePackageId -ceq $f.baseline.packageId -and $r.baselineSha256 -ceq $f.baseline.sha256 -and $r.inputCount -eq 2)
    Assert ($script:collections -eq 1)
    $after=@(Get-ChildItem -LiteralPath $script:GcuEvidenceWorkspace -File -Recurse|ForEach-Object { $_.FullName+':'+(Get-FileHash -LiteralPath $_.FullName).Hash })
    Assert (($before -join '|') -ceq ($after -join '|'))
    Assert (-not(Test-Path -LiteralPath $script:GcuEvidenceResults))
}
Check 'scope and runtime property order do not change meaning' {
    $f=New-BaselineFixture
    Rewrite-Candidate $f {param($m)
        foreach($name in 'scope','runtime'){
            $reversed=[ordered]@{};$keys=@($m.$name.PSObject.Properties.Name);[array]::Reverse($keys)
            foreach($key in $keys){$reversed[$key]=$m.$name.$key};$m.$name=[pscustomobject]$reversed
        }
    }
    Assert ((Test-GcuCpuAppBaseline $f.candidate.packageId $f.candidate.sha256).status -ceq 'verified')
}
Check 'missing or malformed baseline is not replaced with the candidate' {
    foreach($text in @('', '{', '{"schemaVersion":2}', '{"schemaVersion":1,"packageId":"invalid","sha256":"bad"}')){
        $f=New-BaselineFixture
        [IO.File]::WriteAllText($script:GcuCpuAppBaselinePath,$text)
        Assert-Rejected {Test-GcuCpuAppBaseline $f.candidate.packageId $f.candidate.sha256}
        Assert ([IO.File]::ReadAllText($script:GcuCpuAppBaselinePath) -ceq $text)
    }
    $f=New-BaselineFixture;$script:GcuCpuAppBaselinePath=Join-Path $script:GcuEvidenceWorkspace 'missing.json'
    Assert-Rejected {Test-GcuCpuAppBaseline $f.candidate.packageId $f.candidate.sha256}
    Assert (-not(Test-Path -LiteralPath $script:GcuCpuAppBaselinePath))
}
Check 'baseline bytes must match the independently recorded digest' {
    $f=New-BaselineFixture;[IO.File]::AppendAllText($f.baseline.path,' ')
    Assert-Rejected {Test-GcuCpuAppBaseline $f.candidate.packageId $f.candidate.sha256}
}
Check 'candidate bytes must match the prepared digest' {
    $f=New-BaselineFixture;[IO.File]::AppendAllText($f.candidate.path,' ')
    Assert-Rejected {Test-GcuCpuAppBaseline $f.candidate.packageId $f.candidate.sha256}
}
Check 'the baseline cannot be used as the actual run' {
    $f=New-BaselineFixture
    Assert-Rejected {Test-GcuCpuAppBaseline $f.baseline.packageId $f.baseline.sha256}
}
Check 'changed scope values types or extra fields are rejected' {
    foreach($change in @({param($m)$m.scope.warmups=3},{param($m)$m.scope.load='true'},{param($m)$m.scope|Add-Member noteproperty extra $true})){
        $f=New-BaselineFixture;Rewrite-Candidate $f $change
        Assert-Rejected {Test-GcuCpuAppBaseline $f.candidate.packageId $f.candidate.sha256}
    }
}
Check 'changed runtime or extra runtime fields are rejected' {
    foreach($change in @({param($m)$m.runtime.powershellVersion='0.0'},{param($m)$m.runtime|Add-Member noteproperty extra 'other'})){
        $f=New-BaselineFixture;Rewrite-Candidate $f $change
        Assert-Rejected {Test-GcuCpuAppBaseline $f.candidate.packageId $f.candidate.sha256}
    }
}
Check 'input path order digest and count must match the baseline' {
    foreach($change in @({param($m)$m.files[0].path='other.dll'},{param($m)$m.files[0].sha256='B'*64},{param($m)[array]::Reverse($m.files)},{param($m)$m.files=@($m.files[0])})){
        $f=New-BaselineFixture;Rewrite-Candidate $f $change
        Assert-Rejected {Test-GcuCpuAppBaseline $f.candidate.packageId $f.candidate.sha256}
    }
}
Check 'matching packages still reject a changed current input' {
    $f=New-BaselineFixture;[IO.File]::AppendAllText((Join-Path $script:GcuEvidenceWorkspace 'input-a.dll'),' changed')
    Assert-Rejected {Test-GcuCpuAppBaseline $f.candidate.packageId $f.candidate.sha256}
}
Check 'consumed baseline or candidate cannot pass prelaunch verification' {
    foreach($owner in 'baseline','candidate'){
        foreach($artifact in 'launch.once','launch-completion.json','results','joint'){
            $f=New-BaselineFixture;$id=[Guid]$f.$owner.packageId
            if($artifact -eq 'results'){[void][IO.Directory]::CreateDirectory((Join-Path $script:GcuEvidenceResults $id.ToString('N')))}
            else {
                $path=if($artifact -eq 'joint'){Join-Path $script:GcuEvidenceWorkspace ('outputs/cpu-gpu/'+$id.ToString('D')+'.json')}else{Join-Path ([IO.Path]::GetDirectoryName($f.$owner.path)) $artifact}
                [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path));[IO.File]::WriteAllText($path,'fixture consumed')
            }
            Assert-Rejected {Test-GcuCpuAppBaseline $f.candidate.packageId $f.candidate.sha256}
        }
    }
}
Check 'CLI verify and run cannot be selected together' {
    $text=& (Join-Path $PSHOME 'pwsh.exe') -NoProfile -NonInteractive -File (Join-Path $PSScriptRoot 'Invoke-GcuCpuDiagnostic.ps1') -VerifyPrepared ([Guid]::NewGuid()) -RunPrepared ([Guid]::NewGuid()) -ExpectedSha256 ('A'*64) 2>&1
    Assert ($LASTEXITCODE -ne 0)
}
Check 'real hidden verify entry returns the receipt and rejects changed bytes without running CPU' {
    $f=New-BaselineFixture
    $shim=Join-Path $script:GcuEvidenceWorkspace 'fixture.ps1'
    $wrapper=Join-Path $script:GcuEvidenceWorkspace 'entry.ps1'
    [IO.File]::WriteAllText($shim,@'
. $env:GCU_BASELINE_SOURCE
$script:GcuEvidenceWorkspace=$env:GCU_BASELINE_FIXTURE
$script:GcuCpuPackageRoot=Join-Path $script:GcuEvidenceWorkspace 'packages'
$script:GcuEvidenceResults=Join-Path $script:GcuEvidenceWorkspace 'results'
$script:GcuCpuAppBaselinePath=Join-Path $script:GcuEvidenceWorkspace 'app-input-baseline.json'
function Get-GcuCpuPackageFiles {
    foreach($name in 'input-a.dll','input-b.dll'){
        [pscustomobject]@{path=$name;sha256=(Get-FileHash -LiteralPath (Join-Path $script:GcuEvidenceWorkspace $name)).Hash}
    }
}
function Invoke-GcuNativeCpuPackage { throw 'Verify must not execute CPU.' }
function Test-GcuCpuHistory { throw 'Verify must not call history.' }
'@)
    [IO.File]::WriteAllText($wrapper,@'
function global:Join-Path {
    param($Path,$ChildPath)
    if($Path -ceq $env:GCU_BASELINE_TOOL -and $ChildPath -ceq 'CpuPackage.ps1'){return $env:GCU_BASELINE_SHIM}
    Microsoft.PowerShell.Management\Join-Path -Path $Path -ChildPath $ChildPath
}
& $env:GCU_BASELINE_ENTRY -VerifyPrepared $env:GCU_BASELINE_ID -ExpectedSha256 $env:GCU_BASELINE_SHA
exit $LASTEXITCODE
'@)
    foreach($changed in @($false,$true)){
        if($changed){[IO.File]::AppendAllText($f.candidate.path,' ')}
        $start=[Diagnostics.ProcessStartInfo]::new((Join-Path $PSHOME 'pwsh.exe'))
        $start.UseShellExecute=$false;$start.CreateNoWindow=$true;$start.WindowStyle=[Diagnostics.ProcessWindowStyle]::Hidden
        $start.RedirectStandardOutput=$true;$start.RedirectStandardError=$true
        foreach($argument in @('-NoProfile','-NonInteractive','-File',$wrapper)){$start.ArgumentList.Add($argument)}
        $start.Environment['GCU_BASELINE_SOURCE']=Join-Path $PSScriptRoot 'CpuPackage.ps1'
        $start.Environment['GCU_BASELINE_TOOL']=$PSScriptRoot;$start.Environment['GCU_BASELINE_SHIM']=$shim
        $start.Environment['GCU_BASELINE_ENTRY']=Join-Path $PSScriptRoot 'Invoke-GcuCpuDiagnostic.ps1'
        $start.Environment['GCU_BASELINE_FIXTURE']=$script:GcuEvidenceWorkspace
        $start.Environment['GCU_BASELINE_ID']=$f.candidate.packageId;$start.Environment['GCU_BASELINE_SHA']=$f.candidate.sha256
        $process=[Diagnostics.Process]::Start($start)
        try {
            $stdout=$process.StandardOutput.ReadToEndAsync();$stderr=$process.StandardError.ReadToEndAsync()
            $process.WaitForExit();$text=$stdout.GetAwaiter().GetResult();$errorText=$stderr.GetAwaiter().GetResult()
            if($changed){Assert ($process.ExitCode -eq 2 -and $text.Length -eq 0 -and $errorText.Length -gt 0)}
            else {
                $receipt=$text|ConvertFrom-Json
                Assert ($process.ExitCode -eq 0 -and $errorText.Length -eq 0 -and $receipt.status -ceq 'verified' -and $receipt.packageId -ceq $f.candidate.packageId -and $receipt.baselinePackageId -ceq $f.baseline.packageId)
            }
        }finally{$process.Dispose()}
        Assert (-not(Test-Path -LiteralPath $script:GcuEvidenceResults) -and -not(Test-Path -LiteralPath (Join-Path ([IO.Path]::GetDirectoryName($f.candidate.path)) 'launch.once')))
    }
}
Finish-Tests
