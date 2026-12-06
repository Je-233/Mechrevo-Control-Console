$ErrorActionPreference='Stop'
$workspace=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$expected='D:\Tools\Codex\Codex Project\Control Panel-Enhanced​​\Performance Measurement-Module​​'
if(-not [StringComparer]::OrdinalIgnoreCase.Equals($workspace,$expected)){throw 'Run from the authorized project.'}
$run=Join-Path $PSScriptRoot ('evidence/verify-'+[Guid]::NewGuid().ToString('N'))
$runtime=Join-Path $run 'runtime'; [void][IO.Directory]::CreateDirectory($runtime)
$env:TEMP=$runtime; $env:TMP=$runtime; $env:PSModuleAnalysisCachePath=Join-Path $runtime 'module.cache'
$env:POWERSHELL_TELEMETRY_OPTOUT='1'; $env:POWERSHELL_UPDATECHECK='Off'
$results=[Collections.Generic.List[object]]::new()
foreach($scriptFile in Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.ps1' -File){
 $tokens=$null;$errors=$null
 $null=[Management.Automation.Language.Parser]::ParseFile($scriptFile.FullName,[ref]$tokens,[ref]$errors)
 if($errors.Count){throw "Syntax error in $($scriptFile.Name)"}
}
foreach($suite in @('MqttStatus','OffsetProbe','ReadOnlyState','Entry')){
 $log=Join-Path $run "$suite.txt"
 & (Join-Path $PSHOME 'pwsh.exe') -NoProfile -NonInteractive -File (Join-Path $PSScriptRoot "$suite.Tests.ps1") *> $log
 $exitCode=$LASTEXITCODE
 $results.Add([pscustomobject]@{suite=$suite;exitCode=$exitCode;summary=(Get-Content -LiteralPath $log -Tail 1);log=$log})
}
$results|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $run 'verification.json') -Encoding utf8
$results|ConvertTo-Json -Depth 4
if(@($results|Where-Object exitCode -ne 0).Count){exit 1}
