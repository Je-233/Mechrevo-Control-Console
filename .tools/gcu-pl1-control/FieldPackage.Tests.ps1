. (Join-Path $PSScriptRoot 'TestSupport.ps1')
$source=Join-Path $PSScriptRoot 'FieldPackage.ps1';if(Test-Path $source){. $source}
$script:GcuPackageRoot=Join-Path $PSScriptRoot ('evidence/package-'+[Guid]::NewGuid().ToString('N'))
$entry=Join-Path $PSScriptRoot 'Invoke-GcuPl1Diagnostic.ps1'
function Invoke-HistoryPackage($Prepared,[scriptblock]$History,[scriptblock]$Action){
    $arguments=@{PackageId=$Prepared.packageId;ExpectedSha256=$Prepared.sha256;Execute=$Action}
    if((Get-Command Invoke-GcuPreparedPackage).Parameters.ContainsKey('CheckHistory')){$arguments.CheckHistory=$History}
    Invoke-GcuPreparedPackage @arguments
}
Check 'history rejection occurs before execution and launch consumption' {
    $prepared=New-GcuFieldPackage;$state=@{history=0;execute=0}
    $marker=Join-Path (Split-Path $prepared.path) 'launch.once'
    $history={Assert (-not (Test-Path -LiteralPath $marker));$state.history++;throw 'synthetic history blocked'}.GetNewClosure()
    $action={$state.execute++;@{status='synthetic_completed';path='test'}}.GetNewClosure()
    $rejected=$false
    try {Invoke-HistoryPackage $prepared $history $action|Out-Null}catch{$rejected=$true}
    Assert ($state.execute -eq 0 -and -not (Test-Path -LiteralPath $marker))
    Assert ($rejected -and $state.history -eq 1)
}
Check 'allowed history runs before marker and then permits exactly one execution' {
    $prepared=New-GcuFieldPackage;$events=[Collections.Generic.List[string]]::new()
    $marker=Join-Path (Split-Path $prepared.path) 'launch.once'
    $history={Assert (-not (Test-Path -LiteralPath $marker));$events.Add('history')}.GetNewClosure()
    $action={Assert (Test-Path -LiteralPath $marker);$events.Add('execute');@{status='synthetic_completed';path='test'}}.GetNewClosure()
    $reply=Invoke-HistoryPackage $prepared $history $action
    Assert (($events -join ',') -ceq 'history,execute' -and $reply.status -ceq 'synthetic_completed')
}
Check 'ordinary package binds history script calibration and dotnet runtime dependencies' {
    $prepared=New-GcuFieldPackage
    $files=(Get-Content -LiteralPath $prepared.path -Raw|ConvertFrom-Json).files
    $paths=@($files.path.ForEach({$_.Replace('\','/')}))
    Assert ($paths -ccontains '.tools/gcu-pl1-control/MeasurementHistory.ps1')
    Assert ($paths -ccontains '.tools/dotnet/dotnet.exe')
    Assert (@($paths|Where-Object {$_ -like '.build/gmp/bin/*/Release/net10.0/*.runtimeconfig.json'}).Count -gt 0)
    Assert (@($paths|Where-Object {$_ -like '.build/gmp/bin/*/Release/net10.0/*.deps.json'}).Count -gt 0)
    Assert (@($paths|Where-Object {$_ -like '.build/gmp/bin/*/Release/net10.0/*.dll'}).Count -gt 0)
    Assert (@($paths|Where-Object {$_ -like '.tools/dotnet/host/fxr/*/hostfxr.dll'}).Count -gt 0)
    Assert (@($paths|Where-Object {$_ -like '.tools/dotnet/shared/Microsoft.NETCore.App/*/coreclr.dll'}).Count -gt 0)
}
Check 'default CLI only displays scope and exposes no automatic action' {
    $text=& (Join-Path $PSHOME 'pwsh.exe') -NoProfile -NonInteractive -File $entry 2>&1
    Assert ($LASTEXITCODE -eq 0);Assert (($text -join '') -match 'Prepare');Assert (($text -join '') -match '不会|仅')
}
Check 'prepare pins project files and duplicate package does not overwrite' {
    $id=[Guid]::NewGuid();$p=New-GcuFieldPackage $id
    Assert ($p.status -ceq 'prepared' -and -not $p.executed)
    Assert ($p.sha256 -cmatch '\A[0-9A-F]{64}\z');Assert (Test-Path -LiteralPath $p.path)
    $manifest=Get-Content -LiteralPath $p.path -Raw|ConvertFrom-Json
    Assert ($manifest.files.Count -gt 10);Assert ($manifest.runtime.processArchitecture -ceq 'X64')
    Assert-Rejected {New-GcuFieldPackage $id}
    Assert ((Get-FileHash -LiteralPath $p.path).Hash -ceq $p.sha256)
}
Check 'wrong package digest rejects before injected execution or launch marker' {
    $p=New-GcuFieldPackage ([Guid]::NewGuid());$s=@{calls=0}
    Assert-Rejected {Invoke-GcuPreparedPackage -PackageId $p.packageId -ExpectedSha256 ('0'*64) -CheckHistory {} -Execute {$s.calls++}.GetNewClosure()}
    Assert ($s.calls -eq 0);Assert (-not (Test-Path -LiteralPath (Join-Path (Split-Path $p.path) 'launch.once')))
}
Check 'tampered manifest cannot omit fixed inputs even with its new file digest' {
    $p=New-GcuFieldPackage ([Guid]::NewGuid());$s=@{calls=0}
    $m=Get-Content -LiteralPath $p.path -Raw|ConvertFrom-Json -Depth 10
    $m.files=@($m.files|Select-Object -Skip 1)
    [IO.File]::WriteAllText($p.path,($m|ConvertTo-Json -Depth 10))
    $hash=(Get-FileHash -LiteralPath $p.path).Hash
    Assert-Rejected {Invoke-GcuPreparedPackage -PackageId $p.packageId -ExpectedSha256 $hash -CheckHistory {} -Execute {$s.calls++}.GetNewClosure()}
    Assert ($s.calls -eq 0)
}
Check 'fixed package can execute injected action only once and never logs its secrets' {
    $p=New-GcuFieldPackage ([Guid]::NewGuid());$s=@{calls=0}
    $action={param($package)$s.calls++;return @{status='synthetic_completed';path='test';password='secret-not-written'}}.GetNewClosure()
    $r=Invoke-GcuPreparedPackage -PackageId $p.packageId -ExpectedSha256 $p.sha256 -CheckHistory {} -Execute $action
    Assert ($r.status -ceq 'synthetic_completed');Assert ($s.calls -eq 1)
    Assert-Rejected {Invoke-GcuPreparedPackage -PackageId $p.packageId -ExpectedSha256 $p.sha256 -CheckHistory {} -Execute $action}
    Assert ($s.calls -eq 1)
    $saved=Get-Content -LiteralPath (Join-Path (Split-Path $p.path) 'launch-completion.json') -Raw
    Assert ($saved -notmatch 'secret-not-written|password')
}
Check 'failed injected launch is retained without retry or raw error text' {
    $p=New-GcuFieldPackage ([Guid]::NewGuid());$s=@{calls=0}
    $r=Invoke-GcuPreparedPackage -PackageId $p.packageId -ExpectedSha256 $p.sha256 -CheckHistory {} -Execute {$s.calls++;throw 'secret-exception-value'}.GetNewClosure()
    Assert ($r.status -ceq 'launch_failed');Assert ($s.calls -eq 1)
    $saved=Get-Content -LiteralPath (Join-Path (Split-Path $p.path) 'launch-completion.json') -Raw
    Assert ($saved -notmatch 'secret-exception-value')
}
Check 'missing package rejects before injected execution' {
    $state=@{execute=0}
    $prepared=@{packageId=[Guid]::NewGuid();sha256='0'*64}
    Assert-Rejected {Invoke-HistoryPackage $prepared {} {$state.execute++}.GetNewClosure()}
    Assert ($state.execute -eq 0)
}
Finish-Tests
