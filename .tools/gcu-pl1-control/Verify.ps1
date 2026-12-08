$ErrorActionPreference='Stop'
$workspace=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$expected='D:\Tools\Codex\Codex Project\Control Panel-Enhanced​​\Performance Measurement-Module​​'
if(-not [StringComparer]::OrdinalIgnoreCase.Equals($workspace,$expected)){throw 'Run from the authorized project.'}
$run=Join-Path $PSScriptRoot ('evidence/verify-'+[Guid]::NewGuid().ToString('N'))
$runtime=Join-Path $run 'runtime';[void][IO.Directory]::CreateDirectory($runtime)
foreach($name in @('TEMP','TMP','APPDATA','LOCALAPPDATA','USERPROFILE','DOTNET_CLI_HOME','XDG_CACHE_HOME','XDG_CONFIG_HOME')){
    $directory=Join-Path $runtime $name;[void][IO.Directory]::CreateDirectory($directory);[Environment]::SetEnvironmentVariable($name,$directory,'Process')
}
$env:PSModuleAnalysisCachePath=Join-Path $runtime 'module.cache'
$env:POWERSHELL_TELEMETRY_OPTOUT='1';$env:POWERSHELL_UPDATECHECK='Off'
$results=[Collections.Generic.List[object]]::new()
foreach($file in Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.ps1' -File){
    $tokens=$null;$errors=$null
    $null=[Management.Automation.Language.Parser]::ParseFile($file.FullName,[ref]$tokens,[ref]$errors)
    if($errors.Count){throw "Syntax error in $($file.Name)"}
}
foreach($suite in @('ProfileSnapshot','Entry','OfflineFlow','StatusWindow','PersistentMqtt','RunEvidence','SessionRunner','ConnectionIdentity','SocketTransport','FileFirmwareBoundary','FieldPackage','FieldSession','NestedSession','CpuFlow','CpuWork','CpuPackage','CpuBaseline','CpuEntryEncoding','CpuIntegration','PollingDeadline','HeartbeatDeadline','RecoveryProtocol','RecoverySource','RecoverySource077','RecoveryGeneralization','RecoverySession','RecoveryEvidence','RecoveryPackage','RecoveryIntegration')){
    $log=Join-Path $run ($suite+'.txt')
    & (Join-Path $PSHOME 'pwsh.exe') -NoProfile -NonInteractive -File (Join-Path $PSScriptRoot ($suite+'.Tests.ps1')) *> $log
    $results.Add([pscustomobject]@{suite=$suite;exitCode=$LASTEXITCODE;summary=(Get-Content -LiteralPath $log -Tail 1);log=$log})
}
$results|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $run 'verification.json') -Encoding utf8
$results|ConvertTo-Json -Depth 4
if(@($results|Where-Object exitCode -ne 0).Count){exit 1}
