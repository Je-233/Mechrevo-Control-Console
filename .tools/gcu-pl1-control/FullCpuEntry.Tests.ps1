. (Join-Path $PSScriptRoot 'TestSupport.ps1')
$script:entryFixture=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot ('../gcu-full-cpu-implementation-20261211/fixtures/entry-'+[Guid]::NewGuid().ToString('N'))))
[void][IO.Directory]::CreateDirectory($script:entryFixture)
$startSource=Join-Path $PSScriptRoot 'Start-GcuFullCpuMeasurement.ps1'
$invokeSource=Join-Path $PSScriptRoot 'Invoke-GcuFullCpuMeasurement.ps1'
. $startSource
function Receipt($Id,$Hash,$Power){[pscustomobject]@{status='verified';packageId=$Id.ToString('D');sha256=$Hash.ToUpperInvariant();applyPl1=$Power;measurementKind="cpu_gaming${Power}_4w3s_v1"}}
Check 'verify precedes one elevation with the same identity hash and full kind' {
    foreach($power in 60,75){
        $script:events=[Collections.Generic.List[string]]::new();$id=[Guid]::NewGuid();$hash='a'*64
        $r=Invoke-GcuFullCpuLaunch $id $hash $power -Verify {
            param($i,$h,$p,$kind) Assert ($i -eq $id -and $h -ceq $hash -and $p -eq $power -and $kind -ceq "cpu_gaming${power}_4w3s_v1")
            $script:events.Add('verify');Receipt $i $h $p
        } -Cancelled {$script:events.Add('cancel_check');$false} -Elevate {
            param($i,$h,$p,$kind) Assert ($i -eq $id -and $h -ceq $hash -and $p -eq $power -and $kind -ceq "cpu_gaming${power}_4w3s_v1")
            $script:events.Add('elevate');'fake-process'
        }
        Assert ($r -ceq 'fake-process' -and ($script:events -join ',') -ceq 'verify,cancel_check,elevate')
    }
}
Check 'verification identity failure or pre-UAC cancellation never elevates' {
    foreach($fault in 'throw','id','hash','power','kind','cancel'){
        $script:elevations=0;$id=[Guid]::NewGuid()
        $action={Invoke-GcuFullCpuLaunch $id ('A'*64) 60 -Verify {
            param($i,$h,$p,$k) if($fault -eq 'throw'){throw 'simulated verification rejection'}
            $r=Receipt $i $h $p
            switch($fault){id {$r.packageId=[Guid]::NewGuid().ToString('D')};hash {$r.sha256='B'*64};power {$r.applyPl1=75};kind {$r.measurementKind='cpu_gaming75_monster_probe_v1'}}
            $r
        } -Cancelled {$fault -eq 'cancel'} -Elevate {$script:elevations++;throw 'must not elevate'}}
        if($fault -eq 'cancel'){Assert ($null -eq (& $action))}else{Assert-Rejected $action}
        Assert ($script:elevations -eq 0)
    }
}
Check 'UAC rejection and unknown launch do not retry or advance to another power' {
    foreach($fault in 'denied','unknown'){
        $script:elevations=0;$id=[Guid]::NewGuid()
        Assert-Rejected {Invoke-GcuFullCpuLaunch $id ('A'*64) 75 -Verify {param($i,$h,$p,$k) Receipt $i $h $p} -Cancelled {$false} -Elevate {
            $script:elevations++;if($fault -eq 'denied'){throw 'simulated UAC denial'};return $null
        }}
        Assert ($script:elevations -eq 1)
    }
}

$shim=Join-Path $script:entryFixture 'shim.ps1';$wrapper=Join-Path $script:entryFixture 'entry.ps1'
[IO.File]::WriteAllText($shim,@'
function Assert-GcuEvidencePath($Path){if(-not [IO.Path]::GetFullPath($Path).StartsWith($env:GCU_FULL_ENTRY_FIXTURE+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'fixture boundary escaped'}}
function New-GcuCpuPackage {param($PackageId,[switch]$FullMeasurement,[switch]$Gaming60) @{status='prepared';operation='prepare';full=[bool]$FullMeasurement;gaming60=[bool]$Gaming60}}
function Test-GcuCpuAppBaseline {param($PackageId,$ExpectedSha256,[switch]$FullMeasurement,[switch]$Gaming60) @{status='verified';operation='verify';full=[bool]$FullMeasurement;gaming60=[bool]$Gaming60}}
function Invoke-GcuPreparedCpuPackage {param($PackageId,$ExpectedSha256,[switch]$FullMeasurement,[switch]$Gaming60,$CheckHistory,$Execute) @{status='diagnostic_completed';operation='run';full=[bool]$FullMeasurement;gaming60=[bool]$Gaming60}}
function Invoke-GcuNativeCpuPackage {throw 'native boundary forbidden'}
function Test-GcuCpuHistory {throw 'real history forbidden'}
'@)
[IO.File]::WriteAllText($wrapper,@'
function global:Join-Path {
    param($Path,$ChildPath)
    if($Path -ceq $env:GCU_FULL_ENTRY_TOOL){
        if($ChildPath -ceq 'CpuPackage.ps1'){return $env:GCU_FULL_ENTRY_SHIM}
        if($ChildPath.StartsWith('evidence/')){return Microsoft.PowerShell.Management\Join-Path $env:GCU_FULL_ENTRY_FIXTURE $ChildPath}
    }
    Microsoft.PowerShell.Management\Join-Path $Path $ChildPath
}
$arguments=@{AppliedPl1=[int]$env:GCU_FULL_ENTRY_POWER;ExpectedSha256=('A'*64)}
switch($env:GCU_FULL_ENTRY_ACTION){
    prepare {$arguments.Remove('ExpectedSha256');$arguments.Prepare=$true;$arguments.PackageId=$env:GCU_FULL_ENTRY_ID}
    verify {$arguments.VerifyPrepared=$env:GCU_FULL_ENTRY_ID}
    run {$arguments.RunPrepared=$env:GCU_FULL_ENTRY_ID}
}
& $env:GCU_FULL_ENTRY_SOURCE @arguments
exit $LASTEXITCODE
'@)
Check 'prepare verify and run select exactly one full power through production entry with all native edges shimmed' {
    foreach($mode in 'prepare','verify','run'){
        foreach($power in 60,75){
            $id=[Guid]::NewGuid();$fixture=[IO.Directory]::CreateDirectory((Join-Path $script:entryFixture $id.ToString('N'))).FullName
            $start=[Diagnostics.ProcessStartInfo]::new((Join-Path $PSHOME 'pwsh.exe'));$start.UseShellExecute=$false;$start.CreateNoWindow=$true
            $start.WindowStyle=[Diagnostics.ProcessWindowStyle]::Hidden;$start.RedirectStandardOutput=$true;$start.RedirectStandardError=$true
            foreach($arg in '-NoProfile','-NonInteractive','-File',$wrapper){$start.ArgumentList.Add($arg)}
            $start.Environment['GCU_FULL_ENTRY_FIXTURE']=$fixture;$start.Environment['GCU_FULL_ENTRY_TOOL']=$PSScriptRoot
            $start.Environment['GCU_FULL_ENTRY_SHIM']=$shim;$start.Environment['GCU_FULL_ENTRY_SOURCE']=$invokeSource
            $start.Environment['GCU_FULL_ENTRY_ACTION']=$mode;$start.Environment['GCU_FULL_ENTRY_POWER']=[string]$power;$start.Environment['GCU_FULL_ENTRY_ID']=$id.ToString('D')
            $p=[Diagnostics.Process]::Start($start)
            try{
                $stdout=$p.StandardOutput.ReadToEndAsync();$stderr=$p.StandardError.ReadToEndAsync();$p.WaitForExit()
                $text=$stdout.GetAwaiter().GetResult();$errorText=$stderr.GetAwaiter().GetResult()
                Assert ($p.ExitCode -eq 0 -and $errorText.Length -eq 0)
                if($mode -eq 'run'){$text=Get-Content -LiteralPath (Join-Path $fixture ('evidence/full-cpu-launch/'+$id.ToString('N')+'/run.stdout.json')) -Raw}
                $r=$text|ConvertFrom-Json;Assert ($r.full -and $r.gaming60 -eq ($power -eq 60) -and $r.operation -ceq $mode)
            }finally{$p.Dispose()}
        }
    }
}
Check 'foreground cancellation waits for started marker forwards once and waits for complete exit with bound receipts' {
    $errors=$null;$tokens=$null;$ast=[Management.Automation.Language.Parser]::ParseFile($startSource,[ref]$tokens,[ref]$errors)
    $body=@($ast.EndBlock.Statements|Where-Object {$_ -is [Management.Automation.Language.TryStatementAst]})
    Assert ($errors.Count -eq 0 -and $body.Count -eq 1)
    function Start-Process {param($FilePath,$Verb,$WindowStyle,$WorkingDirectory,[switch]$PassThru,$ArgumentList)
        Assert ($WindowStyle -ceq 'Hidden' -and $Verb -ceq 'RunAs')
        Assert (($ArgumentList -join '|') -match '\|-AppliedPl1\|60$' -and @($ArgumentList|Where-Object {$_ -ceq '-RunPrepared'}).Count -eq 1)
        $script:fakeProcess
    }
    function Test-GcuCpuAppBaseline {param($PackageId,$ExpectedSha256,[switch]$FullMeasurement,[switch]$Gaming60)
        Assert ($FullMeasurement -and $Gaming60);Receipt $PackageId $ExpectedSha256 60
    }
    function Assert-GcuEvidencePath($Path){Assert ([IO.Path]::GetFullPath($Path).StartsWith($script:entryFixture+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase))}
    function Write-GcuEvidenceFile($Path,$Bytes){
        Assert-GcuEvidencePath $Path
        if([IO.Path]::GetFileName($Path) -ceq 'cancel.request'){$script:cancelWrites++}
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($Path));$stream=[IO.File]::Open($Path,[IO.FileMode]::CreateNew)
        try{$stream.Write($Bytes)}finally{$stream.Dispose()}
    }
    function Start-Sleep {param($Milliseconds)
        $script:polls++
        if($script:polls -eq 1){Assert (-not(Test-Path -LiteralPath $script:runPath));[IO.File]::WriteAllText((Join-Path $launchRoot 'cancel.request'),'cancel')}
        if($script:polls -eq 2){Assert (-not(Test-Path -LiteralPath $script:runPath));[void][IO.Directory]::CreateDirectory($script:runPath);[IO.File]::WriteAllText((Join-Path $script:runPath 'started.once'),$PackageId.ToString('D'))}
        if($script:polls -eq 4){$script:fakeProcess.HasExited=$true}
    }
    $PackageId=[Guid]::NewGuid();$ExpectedSha256='A'*64;$AppliedPl1=60;$workspace=$script:entryFixture
    $launchRoot=[IO.Directory]::CreateDirectory((Join-Path $script:entryFixture ('launch/'+$PackageId.ToString('N')))).FullName
    $script:GcuEvidenceResults=Join-Path $script:entryFixture 'results';$script:runPath=Join-Path $script:GcuEvidenceResults $PackageId.ToString('N')
    $process=$null;$kind='cpu_gaming60_4w3s_v1';$code=2;$nativeCode=$null;$state='launch_unconfirmed';$intentWritten=$false;$cancelError=$false
    $script:cancelWrites=0;$script:polls=0;$script:waits=0;$script:disposed=$false
    $script:fakeProcess=[pscustomobject]@{HasExited=$false;ExitCode=1}
    $script:fakeProcess|Add-Member -MemberType ScriptMethod -Name Refresh -Value {}
    $script:fakeProcess|Add-Member -MemberType ScriptMethod -Name WaitForExit -Value {Assert $this.HasExited;$script:waits++}
    $script:fakeProcess|Add-Member -MemberType ScriptMethod -Name Dispose -Value {$script:disposed=$true}
    $testBody=$body[0].Extent.Text -replace "\}catch\{\[Console\]::Error\.WriteLine\('[^']+'\)\}",'}catch{throw}'
    $fragment=Join-Path $script:entryFixture 'foreground-body.ps1'
    [IO.File]::WriteAllText($fragment,$testBody)
    . $fragment
    Assert ($script:polls -eq 4 -and $script:cancelWrites -eq 1 -and $script:waits -ge 1 -and $script:disposed)
    Assert ((Get-Content -LiteralPath (Join-Path $script:runPath 'cancel.request') -Raw) -ceq 'cancel')
    foreach($name in 'launch-intent.json','verification.json','exit.json'){
        $receipt=Get-Content -LiteralPath (Join-Path $launchRoot $name) -Raw|ConvertFrom-Json
        Assert ($receipt.packageId -ceq $PackageId.ToString('D') -and $receipt.sha256 -ceq $ExpectedSha256 -and $receipt.applyPl1 -eq 60 -and $receipt.measurementKind -ceq $kind)
        Assert ([DateTimeOffset]::Parse($receipt.atUtc) -ne [DateTimeOffset]::MinValue)
    }
    Assert ($receipt.exitCode -eq 1 -and $receipt.nativeExitCode -eq 1 -and $receipt.status -ceq 'exited')
}
Check 'default help precedes environment and dependency actions and entry ASTs contain no kill retry GPU or second power loop' {
    foreach($path in $startSource,$invokeSource){
        $tokens=$null;$errors=$null;$ast=[Management.Automation.Language.Parser]::ParseFile($path,[ref]$tokens,[ref]$errors)
        Assert ($errors.Count -eq 0)
        $help=$ast.EndBlock.Statements|Where-Object {$_ -is [Management.Automation.Language.IfStatementAst] -and $_.Extent.Text -match "ParameterSetName -eq 'Help'"}
        Assert (@($help).Count -eq 1 -and $help.Extent.Text -match 'exit 0')
        $commands=$ast.FindAll({param($n)$n -is [Management.Automation.Language.CommandAst]},$true)
        foreach($command in $commands){Assert ($command.GetCommandName() -cnotin @('Stop-Process','taskkill','Invoke-GcuGpu','Start-GcuMonsterProbe'))}
        Assert ($ast.Extent.Text -notmatch '\.Kill\(|foreach\s*\([^)]*(60,75|75,60)')
        $dependency=$commands|Where-Object {$_.Extent.Text -match "^\. \(Join-Path.*'CpuPackage.ps1'"}|Select-Object -First 1
        Assert ($null -ne $dependency -and $help.Extent.StartOffset -lt $dependency.Extent.StartOffset)
    }
}
Finish-Tests
