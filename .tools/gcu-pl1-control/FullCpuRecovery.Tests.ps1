. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'CpuPackage.ps1')
. (Join-Path $PSScriptRoot 'RecoverySource.ps1')
. (Join-Path $PSScriptRoot 'RecoverySession.ps1')
. (Join-Path $PSScriptRoot 'ProtocolTestSupport.ps1')
$workspace=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$fixtureRoot=Join-Path $workspace ('.tools/gcu-full-cpu-implementation-20261211/fixtures/recovery-'+[Guid]::NewGuid().ToString('N'))
$script:GcuRecoveryChecks=Join-Path $fixtureRoot 'checks'
$script:GcuEvidenceWorkspace=$workspace
foreach($entry in @(@{file='RecoveryGeneralization.Tests.ps1';names=@('New-SourceFixture','Fixture-Json','Fixture-Write','Fixture-Hash','Rebind-Fixture','Read-Fixture')},
    @{file='RecoverySession.Tests.ps1';names=@('Source','Run-Recovery','Settings')})){
    $tokens=$null;$errors=$null;$ast=[Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot $entry.file),[ref]$tokens,[ref]$errors)
    foreach($function in $ast.FindAll({param($n)$n -is [Management.Automation.Language.FunctionDefinitionAst]},$false)){
        if($function.Name -in $entry.names){. ([scriptblock]::Create($function.Extent.Text))}
    }
}
function New-FullRecoveryFixture([int]$Power){
    $null=New-SourceFixture 3 $Power;$r=$script:fixture.result;$p=$script:fixture.package
    $package=Fixture-Json "$p/package.json";$package.schemaVersion=4;$package.scope=Get-GcuFullCpuScope -Pl1 $Power;Fixture-Write "$p/package.json" $package
    foreach($name in 'cpu-request.json','cpu-worker-result.json','cpu-diagnostic.json'){
        $v=Fixture-Json "$r/$name";$v.schemaVersion=3;$v.Remove('diagnosticKind');$v.Remove('diagnosticUsable');$v.Remove('stopReason')
        $v.measurementKind="cpu_gaming${Power}_4w3s_v1";$v.packageSha256=Fixture-Hash "$p/package.json";Fixture-Write "$r/$name" $v
    }
    $mPath="$($script:fixture.cpu)/blender-open-data-manifest.json";$m=Fixture-Json $mPath
    $m.captureTrace.Remove('monsterProbe');$m.captureTrace.stageContext.stage='scan';$m.captureTrace.stageContext.measurementKind="cpu_gaming${Power}_4w3s_v1"
    $m.captureTrace.stageContext.workloadId="blender-cpu-5.2.0-full-${Power}w-4w3s-v1"
    foreach($suite in $m.captureTrace.suites){$suite.phase='warmup'}
    Fixture-Write $mPath $m;Rebind-Fixture
}
Check 'full60 and full75 failed sources bind explicit schema4 and CPU3 without rewriting originals' {
    foreach($power in 60,75){
        New-FullRecoveryFixture $power
        $before=@(foreach($p in $script:fixture.bytes.Keys|Sort-Object){$p+':'+(Fixture-Hash $p)}) -join '|'
        $source=Read-Fixture
        Assert ($source.appliedPl1 -eq $power -and $source.baselinePl1 -eq 80)
        $after=@(foreach($p in $script:fixture.bytes.Keys|Sort-Object){$p+':'+(Fixture-Hash $p)}) -join '|'
        Assert ($before -ceq $after)
    }
}
Check 'full recovery source rejects legacy worker kind wrong power and restored source even with rebound hashes' {
    foreach($fault in 'worker','kind','power','restored'){
        New-FullRecoveryFixture 60;$r=$script:fixture.result
        if($fault -eq 'worker'){$v=Fixture-Json "$r/cpu-worker-result.json";$v.schemaVersion=1;Fixture-Write "$r/cpu-worker-result.json" $v}
        if($fault -eq 'kind'){$v=Fixture-Json "$r/cpu-request.json";$v.measurementKind='cpu_gaming75_4w3s_v1';Fixture-Write "$r/cpu-request.json" $v}
        if($fault -eq 'power'){$p="$($script:fixture.cpu)/blender-open-data-manifest.json";$v=Fixture-Json $p;$v.captureTrace.stageContext.requestedPowerLimitW=75;Fixture-Write $p $v}
        if($fault -eq 'restored'){$v=Fixture-Json "$r/completion.json";$v.value.restoreAttempted=$true;Fixture-Write "$r/completion.json" $v}
        Rebind-Fixture;Assert-Rejected {Read-Fixture}
    }
}
Check 'both full powers retain zero-write original and conflict or at most one restore80' {
    foreach($power in 60,75){
        foreach($current in @(80,$power,70)){
            $r=Run-Recovery @{applied=$power;current=$current}
            Assert (@(Settings).Count -eq $(if($current -eq $power){1}else{0}))
            if($current -eq 70){Assert (-not $r.result.restoreAttempted -and $r.result.recovery -ceq 'unconfirmed')}
            else{Assert ($script:peer.pl1 -eq 80)}
        }
    }
}
Finish-Tests
