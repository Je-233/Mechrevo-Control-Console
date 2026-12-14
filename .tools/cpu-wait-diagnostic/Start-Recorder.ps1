#Requires -Version 7.5
param([Parameter(Mandatory)][ValidatePattern('\A[0-9a-fA-F]{64}\z')][string]$ApprovedPlan)
$ErrorActionPreference = 'Stop'
$rootPath = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$pythonPath = Join-Path $rootPath '.tools/b52/5.2/python/bin/python.exe'
$scriptPath = Join-Path $PSScriptRoot 'diagnostic.py'
$arguments = @('-I','-B','-S','-X','utf8',('"' + $scriptPath + '"'),'record','--approved-plan',$ApprovedPlan)
$recorder = Start-Process -FilePath $pythonPath -WorkingDirectory $rootPath -ArgumentList $arguments `
    -Verb RunAs -WindowStyle Hidden -PassThru
try {
    $recorder.WaitForExit()
    exit $recorder.ExitCode
} finally {
    $recorder.Dispose()
}
