$ErrorActionPreference='Stop'
$entry=Join-Path $PSScriptRoot 'Invoke-GcuReadOnlyState.ps1'
$run=Join-Path $PSScriptRoot ('evidence/entry-'+[Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($run)
$script:passed=0; $script:failed=0
function Check([string]$Name,[scriptblock]$Body){try{& $Body;$script:passed++;Write-Output "PASS $Name"}catch{$script:failed++;Write-Output ("FAIL {0}: {1}" -f $Name,$_.Exception.Message)}}
function Assert($Value){if(-not $Value){throw 'assertion failed'}}
function Invoke-Entry([string[]]$Parameters){
 $psi=[Diagnostics.ProcessStartInfo]::new((Join-Path $PSHOME 'pwsh.exe'))
 $psi.UseShellExecute=$false; $psi.CreateNoWindow=$true; $psi.RedirectStandardOutput=$true; $psi.RedirectStandardError=$true
 foreach($value in @('-NoProfile','-NonInteractive','-File',$entry)+$Parameters){$psi.ArgumentList.Add($value)}
 $process=[Diagnostics.Process]::new(); $process.StartInfo=$psi
 try{
  [void]$process.Start(); $stdout=$process.StandardOutput.ReadToEndAsync(); $stderr=$process.StandardError.ReadToEndAsync()
  $process.WaitForExit()
  [pscustomobject]@{Exit=$process.ExitCode;Output=$stdout.GetAwaiter().GetResult();Error=$stderr.GetAwaiter().GetResult()}
 }finally{$process.Dispose()}
}
Check 'default invocation shows usage without status collection' {
 $r=Invoke-Entry @(); Assert ($r.Exit -eq 0); Assert ($r.Output -match '用法'); Assert ($r.Output -notmatch '"service"'); Assert ($r.Error -eq '')
}
Check 'disabled query switch does not collect status' {
 $r=Invoke-Entry @('-QueryService:$false'); Assert ($r.Exit -eq 2); Assert ($r.Output -eq ''); Assert ($r.Error -match '必须显式')
}
Check 'actual file replay emits complete cache report without changing input' {
 $file=Join-Path $run 'status.json'
 [IO.File]::WriteAllText($file,'{"OperatingMode":"2","OfficeProfileIndex":"0","GamingProfileIndex":"1","TurboProfileIndex":"4","CPU_PL1":"75","CPU_PL1Minimum":"10","CPU_PL1Maximum":"80","CPU_PL2":"80","CPU_PL2Minimum":"10","CPU_PL2Maximum":"80","CPU_PL4":"165","CPU_PL4Minimum":"10","CPU_PL4Maximum":"165","Password":"private-fixture-only"}')
 $hash=(Get-FileHash -LiteralPath $file).Hash
 $r=Invoke-Entry @('-ReplayStatus',$file); Assert ($r.Exit -eq 0); Assert ($r.Error -eq '')
 $report=$r.Output|ConvertFrom-Json
 Assert ($report.inputKind -ceq 'offline_replay'); Assert ($report.service.currentProfileIndex -eq 4)
 Assert ($report.service.fields.CPU_PL1 -eq 75); Assert ($report.firmware.status -ceq 'not_collected')
 Assert (-not $report.service.queryAttempted); Assert ($r.Output -notmatch 'private-fixture-only|Password')
 Assert $report.service.fieldsComplete; Assert ($report.service.controlFieldsComplete -ceq $false)
 foreach($name in @('ProfileName','CPU_AmdSPL','CPU_AmdSPPT')){Assert ($null -ne $report.service.fields.PSObject.Properties[$name]); Assert ($null -eq $report.service.fields.$name)}
 Assert ((Get-FileHash -LiteralPath $file).Hash -ceq $hash)
}
Check 'missing and malformed replay files fail without echoing input' {
 $r=Invoke-Entry @('-ReplayStatus',(Join-Path $run 'missing.json')); Assert ($r.Exit -eq 2); Assert ($r.Output -eq '')
 $file=Join-Path $run 'bad.json'; [IO.File]::WriteAllText($file,'{"Password":"private-fixture-only",')
 $r=Invoke-Entry @('-ReplayStatus',$file); Assert ($r.Exit -eq 1)
 Assert (($r.Output|ConvertFrom-Json).service.code -ceq 'invalid_status'); Assert ($r.Output -notmatch 'private-fixture-only|Password')
}
Check 'file replay exposes control fields while keeping exit zero for null additions' {
 $baseJson=[IO.File]::ReadAllText((Join-Path $run 'status.json'))
 foreach($extra in @('"ProfileName":"Mode1_Profile1","CPU_AmdSPL":"35","CPU_AmdSPPT":45','"ProfileName":null,"CPU_AmdSPL":null,"CPU_AmdSPPT":null')){
  $file=Join-Path $run ('control-'+[Guid]::NewGuid().ToString('N')+'.json')
  [IO.File]::WriteAllText($file,$baseJson.Replace('}',(','+$extra+'}'))); $hash=(Get-FileHash -LiteralPath $file).Hash
  $r=Invoke-Entry @('-ReplayStatus',$file); Assert ($r.Exit -eq 0); Assert ($r.Error -eq '')
  $report=$r.Output|ConvertFrom-Json; Assert $report.service.fieldsComplete
  if($extra -match ':null'){
   Assert ($report.service.controlFieldsComplete -ceq $false); Assert ($null -eq $report.service.fields.ProfileName)
  }else{
   Assert $report.service.controlFieldsComplete; Assert ($report.service.fields.ProfileName -ceq 'Mode1_Profile1')
   Assert ($report.service.fields.CPU_AmdSPL -eq 35); Assert ($report.service.fields.CPU_AmdSPPT -eq 45)
  }
  Assert ((Get-FileHash -LiteralPath $file).Hash -ceq $hash)
 }
}
Check 'file replay rejects mistyped control fields with the existing invalid-status exit' {
 $baseJson=[IO.File]::ReadAllText((Join-Path $run 'status.json'))
 foreach($extra in @('"ProfileName":false','"CPU_AmdSPL":"1e0"','"CPU_AmdSPPT":2147483648')){
  $file=Join-Path $run ('invalid-control-'+[Guid]::NewGuid().ToString('N')+'.json')
  [IO.File]::WriteAllText($file,$baseJson.Replace('}',(','+$extra+'}')))
  $r=Invoke-Entry @('-ReplayStatus',$file); Assert ($r.Exit -eq 1); Assert ($r.Error -eq '')
  $report=$r.Output|ConvertFrom-Json; Assert ($report.service.code -ceq 'invalid_status')
  Assert ($report.service.controlFieldsComplete -ceq $false); Assert ($r.Output -notmatch 'private-fixture-only|Password')
 }
}
Check 'file replay preserves a date-shaped profile name as a JSON string' {
 $file=Join-Path $run 'date-name.json'
 [IO.File]::WriteAllText($file,'{"OperatingMode":1,"ProfileName":"2026-12-04T00:00:00Z","CPU_AmdSPL":35,"CPU_AmdSPPT":45}')
 $r=Invoke-Entry @('-ReplayStatus',$file); Assert ($r.Exit -eq 1); Assert ($r.Error -eq '')
 Assert ($r.Output -match '"ProfileName":"2026-12-04T00:00:00Z"')
 $report=$r.Output|ConvertFrom-Json
 Assert ($report.service.code -ceq 'partial_status'); Assert $report.service.controlFieldsComplete
}
Write-Output ("Entry tests: {0} passed, {1} failed" -f $script:passed,$script:failed)
if($script:failed){exit 1}
