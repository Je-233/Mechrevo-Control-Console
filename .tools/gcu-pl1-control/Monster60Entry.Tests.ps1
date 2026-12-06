. (Join-Path $PSScriptRoot 'TestSupport.ps1')
$script:entryFixture=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot ('../gcu-monster-60w-implementation-20261206/ps/entry-'+[Guid]::NewGuid().ToString('N'))))
[void][IO.Directory]::CreateDirectory($script:entryFixture)
$shim=Join-Path $script:entryFixture 'shim.ps1';$wrapper=Join-Path $script:entryFixture 'entry.ps1'
[IO.File]::WriteAllText($shim,@'
function Assert-GcuEvidencePath($Path){if(-not [IO.Path]::GetFullPath($Path).StartsWith($env:GCU60_ENTRY_FIXTURE+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'fixture boundary escaped'}}
function New-GcuCpuPackage {param($PackageId,[switch]$MonsterProbe,[switch]$Gaming60) @{status='prepared';operation='prepare';monster=[bool]$MonsterProbe;gaming60=[bool]$Gaming60}}
function Test-GcuCpuAppBaseline {param($PackageId,$ExpectedSha256,[switch]$MonsterProbe,[switch]$Gaming60) @{status='verified';operation='verify';monster=[bool]$MonsterProbe;gaming60=[bool]$Gaming60}}
function Invoke-GcuPreparedCpuPackage {param($PackageId,$ExpectedSha256,[switch]$MonsterProbe,[switch]$Gaming60,$CheckHistory,$Execute) @{status='diagnostic_completed';operation='run';monster=[bool]$MonsterProbe;gaming60=[bool]$Gaming60}}
function Invoke-GcuNativeCpuPackage {throw 'Native boundary forbidden'}
function Test-GcuCpuHistory {throw 'Real history forbidden'}
'@)
[IO.File]::WriteAllText($wrapper,@'
function global:Join-Path {
    param($Path,$ChildPath)
    if($Path -ceq $env:GCU60_ENTRY_TOOL){
        if($ChildPath -ceq 'CpuPackage.ps1'){return $env:GCU60_ENTRY_SHIM}
        if($ChildPath.StartsWith('evidence/')){return Microsoft.PowerShell.Management\Join-Path $env:GCU60_ENTRY_FIXTURE $ChildPath}
    }
    Microsoft.PowerShell.Management\Join-Path -Path $Path -ChildPath $ChildPath
}
$arguments=@{ExpectedSha256=('A'*64);Gaming60=($env:GCU60_ENTRY_KIND -eq '60')}
switch($env:GCU60_ENTRY_ACTION){
    prepare {$arguments.Remove('ExpectedSha256');$arguments.Prepare=$true;$arguments.PackageId=$env:GCU60_ENTRY_ID}
    verify {$arguments.VerifyPrepared=$env:GCU60_ENTRY_ID}
    run {$arguments.RunPrepared=$env:GCU60_ENTRY_ID}
}
& $env:GCU60_ENTRY_SOURCE @arguments
exit $LASTEXITCODE
'@)
foreach($mode in @('prepare','verify','run')){
    Check ('MonsterEntryPropagatesFixedSelection:'+ $mode) {
        foreach($kind in @('60','75')){
            $id=[Guid]::NewGuid();$fixture=Join-Path $script:entryFixture $id.ToString('N');[void][IO.Directory]::CreateDirectory($fixture)
            $start=[Diagnostics.ProcessStartInfo]::new((Join-Path $PSHOME 'pwsh.exe'))
            $start.UseShellExecute=$false;$start.CreateNoWindow=$true;$start.WindowStyle=[Diagnostics.ProcessWindowStyle]::Hidden
            $start.RedirectStandardOutput=$true;$start.RedirectStandardError=$true
            foreach($arg in @('-NoProfile','-NonInteractive','-File',$wrapper)){$start.ArgumentList.Add($arg)}
            $start.Environment['GCU60_ENTRY_FIXTURE']=$fixture;$start.Environment['GCU60_ENTRY_TOOL']=$PSScriptRoot
            $start.Environment['GCU60_ENTRY_SHIM']=$shim;$start.Environment['GCU60_ENTRY_SOURCE']=Join-Path $PSScriptRoot 'Invoke-GcuMonsterProbe.ps1'
            $start.Environment['GCU60_ENTRY_ACTION']=$mode;$start.Environment['GCU60_ENTRY_KIND']=$kind;$start.Environment['GCU60_ENTRY_ID']=$id.ToString('D')
            $p=[Diagnostics.Process]::Start($start)
            try{
                $stdout=$p.StandardOutput.ReadToEndAsync();$stderr=$p.StandardError.ReadToEndAsync();$p.WaitForExit()
                $text=$stdout.GetAwaiter().GetResult();$errorText=$stderr.GetAwaiter().GetResult()
                Assert ($p.ExitCode -eq 0 -and $errorText.Length -eq 0)
                if($mode -eq 'run'){$text=Get-Content -LiteralPath (Join-Path $fixture ('evidence/monster-launch/'+$id.ToString('N')+'/run.stdout.json')) -Raw}
                $r=$text|ConvertFrom-Json
                Assert ($r.monster -and $r.gaming60 -eq ($kind -eq '60') -and $r.operation -ceq $mode)
            }finally{$p.Dispose()}
        }
    }
}
Check 'MonsterWrapperActualElevationArgumentsCarryOnlyTheFixedSwitch' {
    $ast=[Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot 'Start-GcuMonsterProbe.ps1'),[ref]$null,[ref]$null)
    $call=$ast.FindAll({param($n)$n -is [Management.Automation.Language.CommandAst] -and $n.GetCommandName() -ceq 'Invoke-GcuMonsterLaunch'},$true)[0]
    $scriptblock=$null
    for($i=0;$i -lt $call.CommandElements.Count;$i++){
        $element=$call.CommandElements[$i]
        if($element -is [Management.Automation.Language.CommandParameterAst] -and $element.ParameterName -ceq 'Elevate'){$scriptblock=[scriptblock]::Create($call.CommandElements[$i+1].ScriptBlock.Extent.Text.Trim().Substring(1).TrimEnd().TrimEnd('}'));break}
    }
    Assert ($null -ne $scriptblock)
    $elevatePath=Join-Path $script:entryFixture 'elevate-fragment.ps1'
    [IO.File]::WriteAllText($elevatePath,$scriptblock.ToString())
    function Start-Process {param($FilePath,$Verb,$WindowStyle,$WorkingDirectory,[switch]$PassThru,$ArgumentList) [pscustomobject]@{arguments=$ArgumentList;style=$WindowStyle;verb=$Verb}}
    $workspace=$script:entryFixture
    foreach($gaming in @($true,$false)){
        $id=[Guid]::NewGuid();$r=& $elevatePath $id ('A'*64) $gaming
        Assert ($r.style -ceq 'Hidden' -and $r.verb -ceq 'RunAs')
        Assert ($r.arguments[4] -ceq '-RunPrepared' -and $r.arguments[5] -ceq $id.ToString('D') -and $r.arguments[6] -ceq '-ExpectedSha256' -and $r.arguments[7] -ceq ('A'*64))
        Assert (@($r.arguments|Where-Object {$_ -ceq '-Gaming60'}).Count -eq [int]$gaming)
        Assert ($r.arguments.Count -eq $(if($gaming){9}else{8}))
    }
}
Finish-Tests
