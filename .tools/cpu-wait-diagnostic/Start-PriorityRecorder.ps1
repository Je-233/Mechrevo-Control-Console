#Requires -Version 7.5
param(
    [Parameter(Mandatory)][ValidateSet('control','diagnostic',IgnoreCase=$false)][string]$Variant,
    [Parameter(Mandatory)][ValidatePattern('\A[0-9A-F]{64}\z')][string]$ApprovedPlan
)
$ErrorActionPreference = 'Stop'
$rootPath = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$pythonPath = Join-Path $rootPath '.tools/b52/5.2/python/bin/python.exe'
$entry = Join-Path $PSScriptRoot 'priority_trace.py'
$arguments = @('-I','-B','-S','-X','utf8',('"' + $entry + '"'),'record','--variant',$Variant,'--approved-plan',$ApprovedPlan)
$recorder = Start-Process -FilePath $pythonPath -WorkingDirectory $rootPath -ArgumentList $arguments `
    -Verb RunAs -WindowStyle Hidden -PassThru
try {
    $recorder.WaitForExit()
    exit $recorder.ExitCode
} finally {
    $recorder.Dispose()
}
