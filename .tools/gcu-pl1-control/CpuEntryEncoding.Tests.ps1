. (Join-Path $PSScriptRoot 'TestSupport.ps1')
$entry=Join-Path $PSScriptRoot 'Invoke-GcuCpuDiagnostic.ps1'
$fixture=Join-Path $PSScriptRoot ('evidence/cpu-entry-encoding-'+[Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($fixture)
$inputFile=Join-Path $fixture ('输入-'+[char]0x200b+'.txt')
[IO.File]::WriteAllText($inputFile,'offline input only',[Text.UTF8Encoding]::new($false))
$shim=Join-Path $fixture 'package-fixture.ps1'
$wrapper=Join-Path $fixture 'child.ps1'
[IO.File]::WriteAllText($shim,@'
. $env:GCU_ENCODING_PACKAGE_SCRIPT
$script:GcuCpuPackageRoot=$env:GCU_ENCODING_FIXTURE
function Get-GcuCpuPackageFiles {
    [pscustomobject]@{path=[IO.Path]::GetRelativePath($script:GcuEvidenceWorkspace,$env:GCU_ENCODING_INPUT);sha256=(Get-FileHash -LiteralPath $env:GCU_ENCODING_INPUT).Hash}
}
'@,[Text.UTF8Encoding]::new($false))
[IO.File]::WriteAllText($wrapper,@'
$ErrorActionPreference='Stop'
if($env:GCU_ENCODING_FORCE_ASCII -eq '1'){[Console]::OutputEncoding=[Text.Encoding]::ASCII}
[IO.File]::WriteAllText($env:GCU_ENCODING_HOST_RECORD,([ordered]@{codePage=[Console]::OutputEncoding.CodePage;redirected=[Console]::IsOutputRedirected}|ConvertTo-Json))
function global:Join-Path {
    param($Path,$ChildPath)
    if($Path -ceq $env:GCU_ENCODING_TOOL -and $ChildPath -ceq 'CpuPackage.ps1'){return $env:GCU_ENCODING_SHIM}
    Microsoft.PowerShell.Management\Join-Path -Path $Path -ChildPath $ChildPath
}
if($env:GCU_ENCODING_MODE -eq 'prepare'){
    & $env:GCU_ENCODING_ENTRY -Prepare -PackageId $env:GCU_ENCODING_ID
}else{
    & $env:GCU_ENCODING_ENTRY -RunPrepared $env:GCU_ENCODING_ID -ExpectedSha256 ('0'*64)
}
exit $LASTEXITCODE
'@,[Text.UTF8Encoding]::new($false))

function Invoke-EncodingChild([string]$Mode,[bool]$ForceAscii){
    $id=[Guid]::NewGuid()
    $case=Join-Path $fixture $id.ToString('N');[void][IO.Directory]::CreateDirectory($case)
    $start=[Diagnostics.ProcessStartInfo]::new('C:\Program Files\PowerShell\7\pwsh.exe')
    $start.UseShellExecute=$false;$start.CreateNoWindow=$true;$start.WindowStyle=[Diagnostics.ProcessWindowStyle]::Hidden
    $start.RedirectStandardOutput=$true;$start.RedirectStandardError=$true
    $start.WorkingDirectory=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
    foreach($arg in @('-NoProfile','-NonInteractive','-File',$wrapper)){$start.ArgumentList.Add($arg)}
    foreach($name in @('TEMP','TMP','APPDATA','LOCALAPPDATA','USERPROFILE','DOTNET_CLI_HOME','XDG_CACHE_HOME','XDG_CONFIG_HOME')){
        $start.Environment[$name]=[IO.Directory]::CreateDirectory((Join-Path $case $name)).FullName
    }
    $start.Environment['PSModuleAnalysisCachePath']=Join-Path $case 'module.cache'
    $start.Environment['POWERSHELL_TELEMETRY_OPTOUT']='1';$start.Environment['POWERSHELL_UPDATECHECK']='Off';$start.Environment['DOTNET_CLI_TELEMETRY_OPTOUT']='1'
    $start.Environment['GCU_ENCODING_ENTRY']=$entry;$start.Environment['GCU_ENCODING_TOOL']=$PSScriptRoot
    $start.Environment['GCU_ENCODING_SHIM']=$shim;$start.Environment['GCU_ENCODING_PACKAGE_SCRIPT']=Join-Path $PSScriptRoot 'CpuPackage.ps1'
    $start.Environment['GCU_ENCODING_FIXTURE']=$case;$start.Environment['GCU_ENCODING_INPUT']=$inputFile
    $start.Environment['GCU_ENCODING_ID']=$id.ToString('D');$start.Environment['GCU_ENCODING_MODE']=$Mode
    $start.Environment['GCU_ENCODING_FORCE_ASCII']=if($ForceAscii){'1'}else{'0'}
    $start.Environment['GCU_ENCODING_HOST_RECORD']=Join-Path $case 'host-encoding.json'
    $stdout=[IO.File]::Open((Join-Path $case 'stdout.bin'),[IO.FileMode]::CreateNew)
    $stderr=[IO.File]::Open((Join-Path $case 'stderr.bin'),[IO.FileMode]::CreateNew)
    $process=[Diagnostics.Process]::Start($start)
    try{
        $outTask=$process.StandardOutput.BaseStream.CopyToAsync($stdout)
        $errorTask=$process.StandardError.BaseStream.CopyToAsync($stderr)
        $process.WaitForExit();$null=$outTask.GetAwaiter().GetResult();$null=$errorTask.GetAwaiter().GetResult()
        $code=$process.ExitCode
    }finally{$stdout.Dispose();$stderr.Dispose();$process.Dispose()}
    $utf8=[Text.UTF8Encoding]::new($false,$true)
    [pscustomobject]@{id=$id;directory=$case;exitCode=$code;stdout=$utf8.GetString([IO.File]::ReadAllBytes((Join-Path $case 'stdout.bin')));stderr=$utf8.GetString([IO.File]::ReadAllBytes((Join-Path $case 'stderr.bin')))}
}

Check 'CPU prepare stdout preserves Unicode paths in a real hidden redirected child' {
    foreach($ascii in @($false,$true)){
        $result=Invoke-EncodingChild 'prepare' $ascii
        if($result.exitCode -ne 0){throw ('Prepare failed: '+$result.stderr)}
        $response=$result.stdout|ConvertFrom-Json
        $expected=Join-Path $result.directory ($result.id.ToString('N')+'/package.json')
        if($response.path -cne $expected){throw ('Prepare path lost Unicode characters; forcedAscii='+$ascii)}
        Assert ($response.packageId -ceq $result.id.ToString('D') -and $response.status -ceq 'prepared' -and !$response.executed)
        Assert ($response.sha256 -ceq (Get-FileHash -LiteralPath $expected).Hash)
        Assert ($result.stderr.Length -eq 0)
        Assert (-not(Test-Path -LiteralPath (Join-Path ([IO.Path]::GetDirectoryName($expected)) 'launch.once')))
    }
}
Check 'CPU rejection stderr stays readable UTF8 without launching a package' {
    $result=Invoke-EncodingChild 'reject' $true
    Assert ($result.exitCode -eq 2 -and $result.stdout.Length -eq 0)
    if(-not $result.stderr.Contains('CPU诊断包或恢复历史检查失败')){throw 'CPU rejection message lost Unicode characters.'}
    Assert (-not(Test-Path -LiteralPath (Join-Path $result.directory ($result.id.ToString('N')+'/launch.once'))))
}
Write-Output ('Evidence: '+$fixture)
Finish-Tests
