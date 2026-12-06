. (Join-Path $PSScriptRoot 'TestSupport.ps1')
$entry=Join-Path $PSScriptRoot 'Invoke-GcuProfileCompare.ps1'
$fixtureDir=Join-Path $PSScriptRoot ('evidence/entry-'+[Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($fixtureDir)
$basePath=Join-Path $fixtureDir 'baseline.json';$currentPath=Join-Path $fixtureDir 'current.json'
$mainPath=Join-Path $fixtureDir 'main.json'
[IO.File]::WriteAllBytes($basePath,(Bytes (Profile)))
[IO.File]::WriteAllBytes($currentPath,(Bytes (Profile 75)))
[IO.File]::WriteAllBytes($mainPath,(Bytes 'same'))
$baselineHash=(Get-FileHash -LiteralPath $basePath).Hash
Check 'no argument CLI shows usage without touching inputs' {
    $output=& (Join-Path $PSHOME 'pwsh.exe') -NoProfile -NonInteractive -File $entry 2>&1
    Assert ($LASTEXITCODE -eq 0);Assert (($output -join '') -match '离线|offline')
}
Check 'CLI returns only offline comparison with exact PL1 difference accepted' {
    $output=& (Join-Path $PSHOME 'pwsh.exe') -NoProfile -NonInteractive -File $entry -BaselineProfile $basePath -CurrentProfile $currentPath -BaselineMainOption $mainPath -CurrentMainOption $mainPath -Phase Applied
    Assert ($LASTEXITCODE -eq 0);$r=$output|ConvertFrom-Json
    Assert $r.matched;Assert ($r.inputKind -ceq 'offline_files');Assert (-not $r.hardwareVerified)
    Assert ((Get-FileHash -LiteralPath $basePath).Hash -ceq $baselineHash)
}
Check 'CLI lowercase applied does not accept unchanged PL1' {
    $output=& (Join-Path $PSHOME 'pwsh.exe') -NoProfile -NonInteractive -File $entry -BaselineProfile $basePath -CurrentProfile $basePath -BaselineMainOption $mainPath -CurrentMainOption $mainPath -Phase applied
    Assert ($LASTEXITCODE -eq 1);Assert (-not ($output|ConvertFrom-Json).matched)
}
Check 'CLI rejects extra differences with an actionable path' {
    [IO.File]::WriteAllBytes($currentPath,(Bytes ((Profile 75).Replace('"Offset":0','"Offset":5'))))
    $output=& (Join-Path $PSHOME 'pwsh.exe') -NoProfile -NonInteractive -File $entry -BaselineProfile $basePath -CurrentProfile $currentPath -BaselineMainOption $mainPath -CurrentMainOption $mainPath -Phase Applied
    Assert ($LASTEXITCODE -eq 1);Assert ('/GPU/Offset' -cin ($output|ConvertFrom-Json).differences)
}
Check 'CLI invalid JSON errors do not leak input content' {
    [IO.File]::WriteAllText($currentPath,'{"secret":"do-not-echo",')
    $output=& (Join-Path $PSHOME 'pwsh.exe') -NoProfile -NonInteractive -File $entry -BaselineProfile $basePath -CurrentProfile $currentPath -BaselineMainOption $mainPath -CurrentMainOption $mainPath -Phase Applied 2>&1
    Assert ($LASTEXITCODE -eq 2);Assert (($output -join '') -notmatch 'do-not-echo')
}
Finish-Tests
