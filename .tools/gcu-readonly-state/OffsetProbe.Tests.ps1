$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'Preflight.ReadOnly.ps1')
. (Join-Path $PSScriptRoot 'MqttStatus.ps1')
. (Join-Path $PSScriptRoot 'ReadOnlyState.ps1')
$source=Join-Path $PSScriptRoot 'OffsetProbe.ps1'
if(Test-Path -LiteralPath $source){. $source}
$script:passed=0; $script:failed=0
function Check([string]$Name,[scriptblock]$Body){try{& $Body;$script:passed++;Write-Output "PASS $Name"}catch{$script:failed++;Write-Output ("FAIL {0}: {1}" -f $Name,$_.Exception.Message)}}
function Assert($Value){if(-not $Value){throw 'assertion failed'}}
function Equal($Actual,$Expected){Assert ($Actual -ceq $Expected)}
function New-Fake {
 $manifest=Get-GcuSourceManifest
 $snapshot=[pscustomobject]@{OfficialUiOpen=$false;Connections=@(
  [pscustomobject]@{State='Listen';LocalAddress='0.0.0.0';LocalPort=13688;RemoteAddress='0.0.0.0';RemotePort=0;ProcessId=10;Path=$manifest.Bridge.Path},
  [pscustomobject]@{State='Established';LocalAddress='127.0.0.1';LocalPort=40001;RemoteAddress='127.0.0.1';RemotePort=13688;ProcessId=11;Path=$manifest.Service.Path},
  [pscustomobject]@{State='Established';LocalAddress='127.0.0.1';LocalPort=13688;RemoteAddress='127.0.0.1';RemotePort=40001;ProcessId=10;Path=$manifest.Bridge.Path}
 )}
 $s=[pscustomobject]@{Admin=$true;BadSource=$false;Registry=@{View='Registry64';CustomizeTarget=17;AppType=1};Snapshot=$snapshot;SessionReads=0;ChangeSession=$false;Occupied=$false;Queries=0;Secrets=0;ThrowQuery=$false;EcReads=0;ModeWrites=0;Id='';Reply=[pscustomobject]@{Authenticated=$true;QueryHandshakeCompleted=$true;Retained=$false;OperatingMode=2;GamingProfileIndex=0;OfficeProfileIndex=1;TurboProfileIndex=4;GPU_CoreClockOffset=125;GPU_CoreClockOffsetMaximum=200;GPU_CoreClockOffsetMinimum=0}}
 $b=@{
  IsAdministrator={$s.Admin}.GetNewClosure()
  ReadSource={param($spec) [pscustomobject]@{Path=$spec.Path;Hash=$(if($s.BadSource){'BAD'}else{$spec.Hash});Version=$spec.Version;Role=$spec.Role;Bytes=[byte[]]@()}}.GetNewClosure()
  ReadSession={$s.SessionReads++;if($s.ChangeSession -and $s.SessionReads -gt 1){$s.Snapshot.Connections[1].LocalPort=40002;$s.Snapshot.Connections[2].RemotePort=40002};$s.Snapshot}.GetNewClosure()
  ReadRegistry={$s.Registry}.GetNewClosure()
  ReadLiteral={param($image,$token)
   if($image.Role -eq 'Service'){return 'fake-service'}
   $ids=@(0x70000D27,0x70000DAD,0x70000E21,0x70000EAD,0x70000EEB,0x70000F3B)
   $index=[Array]::IndexOf($ids,$token)
   if($index -ge 0){if($s.Occupied -or $index -eq 0){return 'fake-service'};return 'fake-free-'+$index}
   $s.Secrets++;if($token -eq 0x70000DC7){return 'fake-user'};if($token -eq 0x70000DE9){return 'fake-password'};throw 'unexpected token'
  }.GetNewClosure()
  QueryStatus={param($id,$user,$password) $s.Queries++;$s.Id=$id;if($user -cne 'fake-user' -or $password -cne 'fake-password'){throw 'fake identity mismatch'};if($s.ThrowQuery){throw 'FAKE-SECRET-DO-NOT-RETURN'};$s.Reply}.GetNewClosure()
  ReadEc={$s.EcReads++;throw 'unexpected hardware read'}.GetNewClosure()
  SendMode={$s.ModeWrites++;throw 'unexpected mode write'}.GetNewClosure()
 }
 [pscustomobject]@{State=$s;Boundary=$b}
}
Check 'one query returns cached fields without mode or EC operations' {$f=New-Fake;$r=Invoke-GcuOffsetProbeCore $f.Boundary;Equal $r.code 'cached_status_received';Equal $f.State.Queries 1;Equal $f.State.Id 'fake-free-1';Equal $r.GPU_CoreClockOffset 125;Equal $r.TurboProfileIndex 4;Equal $r.hardwareVerified $false;Equal $r.writable $false;Equal $f.State.EcReads 0;Equal $f.State.ModeWrites 0;Assert (($r|ConvertTo-Json)-notmatch 'fake-user|fake-password')}
Check 'admin rejection prevents query and credential reads' {$f=New-Fake;$f.State.Admin=$false;$r=Invoke-GcuOffsetProbeCore $f.Boundary;Equal $r.code 'requires_admin';Equal $f.State.Queries 0;Equal $f.State.Secrets 0}
Check 'source mismatch prevents query' {$f=New-Fake;$f.State.BadSource=$true;$r=Invoke-GcuOffsetProbeCore $f.Boundary;Equal $r.code 'source_mismatch';Equal $f.State.Queries 0}
Check 'official UI rejection prevents credentials' {$f=New-Fake;$f.State.Snapshot.OfficialUiOpen=$true;$r=Invoke-GcuOffsetProbeCore $f.Boundary;Equal $r.code 'official_ui_open';Equal $f.State.Queries 0;Equal $f.State.Secrets 0}
Check 'branch mismatch prevents query' {$f=New-Fake;$f.State.Registry.CustomizeTarget=1;$r=Invoke-GcuOffsetProbeCore $f.Boundary;Equal $r.code 'branch_mismatch';Equal $f.State.Queries 0}
Check 'occupied identities prevent credentials and query' {$f=New-Fake;$f.State.Occupied=$true;$r=Invoke-GcuOffsetProbeCore $f.Boundary;Equal $r.code 'client_conflict';Equal $f.State.Queries 0;Equal $f.State.Secrets 0}
Check 'session changes prevent credentials and query' {$f=New-Fake;$f.State.ChangeSession=$true;$r=Invoke-GcuOffsetProbeCore $f.Boundary;Equal $r.code 'client_conflict';Equal $f.State.Queries 0;Equal $f.State.Secrets 0}
Check 'missing values remain null' {$f=New-Fake;$f.State.Reply.PSObject.Properties.Remove('GPU_CoreClockOffset');$r=Invoke-GcuOffsetProbeCore $f.Boundary;Equal $r.code 'partial_status';Assert ($null -eq $r.GPU_CoreClockOffset);Equal $r.writable $false}
Check 'retained status cannot confirm query result' {$f=New-Fake;$f.State.Reply.Retained=$true;$r=Invoke-GcuOffsetProbeCore $f.Boundary;Equal $r.code 'query_unconfirmed';Assert ($null -eq $r.GPU_CoreClockOffset)}
Check 'unfinished handshake cannot confirm query result' {$f=New-Fake;$f.State.Reply.QueryHandshakeCompleted=$false;$r=Invoke-GcuOffsetProbeCore $f.Boundary;Equal $r.code 'query_unconfirmed';Assert ($null -eq $r.GPU_CoreClockOffset)}
Check 'query failures are redacted without retry' {$f=New-Fake;$f.State.ThrowQuery=$true;$r=Invoke-GcuOffsetProbeCore $f.Boundary;Equal $r.code 'query_failed';Equal $f.State.Queries 1;Assert (($r|ConvertTo-Json)-notmatch 'FAKE-SECRET')}
Check 'official string fields flow through the frame parser into the probe' {
 $json='{"OperatingMode":"2","GamingProfileIndex":"0","OfficeProfileIndex":"1","TurboProfileIndex":"4","GPU_CoreClockOffset":"125","GPU_CoreClockOffsetMaximum":"200","GPU_CoreClockOffsetMinimum":"0","Password":"FAKE-PRIVATE"}'
 $body=[byte[]]((ConvertTo-GcuMqttString 'Fan/Status')+[Text.Encoding]::UTF8.GetBytes($json));$packet=New-GcuMqttPacket 0x30 $body
 $stream=[IO.MemoryStream]::new([byte[]]$packet,$false);$clock=[Diagnostics.Stopwatch]::StartNew()
 try {$frame=Read-GcuMqttFrame $stream $clock}finally{$stream.Dispose();$clock.Stop()}
 $frame|Add-Member -NotePropertyName Authenticated -NotePropertyValue $true
 $frame|Add-Member -NotePropertyName QueryHandshakeCompleted -NotePropertyValue $true
 $f=New-Fake;$f.State.Reply=$frame;$r=Invoke-GcuOffsetProbeCore $f.Boundary
 Equal $r.code 'cached_status_received';Equal $r.GPU_CoreClockOffset 125;Equal $r.OfficeProfileIndex 1;Equal $r.hardwareVerified $false;Assert (($r|ConvertTo-Json)-notmatch 'FAKE-PRIVATE|Password')
}
Check 'CPU PL projection collects nine fields with one query and no hardware calls' {
 $f=New-Fake
 foreach($pl in @(1,2,4)){
  $f.State.Reply|Add-Member -NotePropertyName "CPU_PL$pl" -NotePropertyValue 55
  $f.State.Reply|Add-Member -NotePropertyName "CPU_PL${pl}Minimum" -NotePropertyValue 10
  $f.State.Reply|Add-Member -NotePropertyName "CPU_PL${pl}Maximum" -NotePropertyValue 120
 }
 $r=Invoke-GcuOffsetProbeCore -Boundary $f.Boundary -CpuPl
 Equal $r.code 'cached_status_received'; Equal $f.State.Queries 1
 foreach($pl in @(1,2,4)){Equal $r."CPU_PL$pl" 55; Equal $r."CPU_PL${pl}Minimum" 10; Equal $r."CPU_PL${pl}Maximum" 120}
 Equal $r.TurboProfileIndex 4; Assert ($null -eq $r.PSObject.Properties['GPU_CoreClockOffset'])
 Equal $r.hardwareVerified $false; Equal $r.writable $false; Equal $f.State.EcReads 0; Equal $f.State.ModeWrites 0
}
Check 'CPU PL missing fields stay unknown without a repeated query' {
 $f=New-Fake; $f.State.Reply|Add-Member -NotePropertyName CPU_PL1 -NotePropertyValue 0
 $r=Invoke-GcuOffsetProbeCore -Boundary $f.Boundary -CpuPl
 Equal $r.code 'partial_status'; Equal $r.CPU_PL1 0
 Assert ($null -ne $r.PSObject.Properties['CPU_PL2']); Assert ($null -eq $r.CPU_PL2); Equal $f.State.Queries 1
}
Check 'CPU PL retained frame cannot confirm values' {
 $f=New-Fake; $f.State.Reply.Retained=$true; $f.State.Reply|Add-Member -NotePropertyName CPU_PL1 -NotePropertyValue 55
 $r=Invoke-GcuOffsetProbeCore -Boundary $f.Boundary -CpuPl
 Equal $r.code 'query_unconfirmed'; Assert ($null -ne $r.PSObject.Properties['CPU_PL1']); Assert ($null -eq $r.CPU_PL1); Equal $f.State.Queries 1
}
Check 'CPU PL metadata preserves observed time without claiming hardware verification' {
 $f=New-Fake; $when=[DateTimeOffset]'2026-11-23T00:00:00Z'
 $f.State.Reply|Add-Member -NotePropertyName ReceivedAtUtc -NotePropertyValue $when
 $r=Invoke-GcuOffsetProbeCore -Boundary $f.Boundary -CpuPl
 Equal $r.receivedAtUtc $when; Equal $r.retained $false; Equal $r.stateSource 'official_service_cached_profile'
}
Check 'CPU PL string frame reaches cached projection without unknown fields' {
 $json='{"OperatingMode":"2","GamingProfileIndex":"0","OfficeProfileIndex":"1","TurboProfileIndex":"4","CPU_PL1":"55","CPU_PL1Minimum":"10","CPU_PL1Maximum":"120","CPU_PL2":"80","CPU_PL2Minimum":"10","CPU_PL2Maximum":"120","CPU_PL4":"145","CPU_PL4Minimum":"10","CPU_PL4Maximum":"165","Password":"FAKE-PRIVATE"}'
 $body=[byte[]]((ConvertTo-GcuMqttString 'Fan/Status')+[Text.Encoding]::UTF8.GetBytes($json))
 $stream=[IO.MemoryStream]::new([byte[]](New-GcuMqttPacket 0x30 $body),$false)
 try{$frame=Read-GcuMqttFrame $stream ([Diagnostics.Stopwatch]::StartNew())}finally{$stream.Dispose()}
 $frame|Add-Member -NotePropertyName Authenticated -NotePropertyValue $true
 $frame|Add-Member -NotePropertyName QueryHandshakeCompleted -NotePropertyValue $true
 $f=New-Fake; $f.State.Reply=$frame
 $r=Invoke-GcuOffsetProbeCore -Boundary $f.Boundary -CpuPl
 Equal $r.code 'cached_status_received'; Equal $r.CPU_PL1 55; Equal $r.CPU_PL2 80; Equal $r.CPU_PL4 145
 Equal $r.CPU_PL4Maximum 165; Equal $f.State.Queries 1; Assert (($r|ConvertTo-Json)-notmatch 'FAKE-PRIVATE|Password')
}
Check 'three control fields reach the report through one simulated CPU query' {
 $json='{"OperatingMode":"1","GamingProfileIndex":"0","OfficeProfileIndex":"1","TurboProfileIndex":"4","CPU_PL1":"80","CPU_PL1Minimum":"10","CPU_PL1Maximum":"80","CPU_PL2":"80","CPU_PL2Minimum":"10","CPU_PL2Maximum":"80","CPU_PL4":"165","CPU_PL4Minimum":"10","CPU_PL4Maximum":"165","ProfileName":"Mode1_Profile1","CPU_AmdSPL":"35","CPU_AmdSPPT":"45","Name":"not-a-source","Password":"FAKE-DO-NOT-RETURN"}'
 $body=[byte[]]((ConvertTo-GcuMqttString 'Fan/Status')+[Text.Encoding]::UTF8.GetBytes($json))
 $stream=[IO.MemoryStream]::new([byte[]](New-GcuMqttPacket 0x30 $body),$false)
 try{$frame=Read-GcuMqttFrame $stream ([Diagnostics.Stopwatch]::StartNew())}finally{$stream.Dispose()}
 $frame|Add-Member -NotePropertyName Authenticated -NotePropertyValue $true
 $frame|Add-Member -NotePropertyName QueryHandshakeCompleted -NotePropertyValue $true
 $f=New-Fake; $f.State.Reply=$frame
 $r=Get-GcuReadOnlyState -Boundary $f.Boundary
 Equal $r.service.code 'cached_status_received'; Equal $r.service.fields.ProfileName 'Mode1_Profile1'
 Equal $r.service.fields.CPU_AmdSPL 35; Equal $r.service.fields.CPU_AmdSPPT 45
 Assert ($r.service.fields.CPU_AmdSPL -is [int]); Assert ($r.service.fields.CPU_AmdSPPT -is [int])
 Assert $r.service.fieldsComplete; Assert $r.service.controlFieldsComplete
 Equal $f.State.Queries 1; Equal $f.State.EcReads 0; Equal $f.State.ModeWrites 0
 Assert (-not $r.hardwareVerified); Assert (-not $r.writable); Assert (-not $r.recoveryConfirmed)
 Assert (($r|ConvertTo-Json -Depth 8)-notmatch 'not-a-source|FAKE-DO-NOT-RETURN|Password|Activated')
}
Check 'absent CPU control fields keep the original query completeness' {
 $f=New-Fake
 foreach($pl in @(1,2,4)){
  $f.State.Reply|Add-Member -NotePropertyName "CPU_PL$pl" -NotePropertyValue 55
  $f.State.Reply|Add-Member -NotePropertyName "CPU_PL${pl}Minimum" -NotePropertyValue 10
  $f.State.Reply|Add-Member -NotePropertyName "CPU_PL${pl}Maximum" -NotePropertyValue 120
 }
 $r=Invoke-GcuOffsetProbeCore -Boundary $f.Boundary -CpuPl
 Equal $r.code 'cached_status_received'; Equal $f.State.Queries 1
 foreach($name in @('ProfileName','CPU_AmdSPL','CPU_AmdSPPT')){Assert ($null -ne $r.PSObject.Properties[$name]); Assert ($null -eq $r.$name)}
 $report=ConvertTo-GcuReadOnlyReport -State $r
 Assert $report.service.fieldsComplete; Assert ($report.service.controlFieldsComplete -ceq $false)
}
Check 'unconfirmed queries do not expose three control fields' {
 foreach($retained in @($false,$true)){
  $f=New-Fake; $f.State.Reply.Retained=$retained; $f.State.Reply.QueryHandshakeCompleted=$retained
  $f.State.Reply|Add-Member -NotePropertyName ProfileName -NotePropertyValue 'Mode1_Profile1'
  $f.State.Reply|Add-Member -NotePropertyName CPU_AmdSPL -NotePropertyValue 35
  $f.State.Reply|Add-Member -NotePropertyName CPU_AmdSPPT -NotePropertyValue 45
  $r=Invoke-GcuOffsetProbeCore -Boundary $f.Boundary -CpuPl
  Equal $r.code 'query_unconfirmed'; Equal $f.State.Queries 1
  foreach($name in @('ProfileName','CPU_AmdSPL','CPU_AmdSPPT')){Assert ($null -ne $r.PSObject.Properties[$name]); Assert ($null -eq $r.$name)}
 }
}
Write-Output ("RESULT passed={0} failed={1}" -f $script:passed,$script:failed)
if($script:failed -gt 0){exit 1}
