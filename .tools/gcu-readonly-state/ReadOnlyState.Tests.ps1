$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'MqttStatus.ps1')
. (Join-Path $PSScriptRoot 'OffsetProbe.ps1')
$source=Join-Path $PSScriptRoot 'ReadOnlyState.ps1'
if(Test-Path -LiteralPath $source){. $source}
$script:passed=0; $script:failed=0
function Check([string]$Name,[scriptblock]$Body){try{& $Body;$script:passed++;Write-Output "PASS $Name"}catch{$script:failed++;Write-Output ("FAIL {0}: {1}" -f $Name,$_.Exception.Message)}}
function Assert($Value){if(-not $Value){throw 'assertion failed'}}
$fixture='{"OperatingMode":"1","OfficeProfileIndex":"0","GamingProfileIndex":"1","TurboProfileIndex":"4","CPU_PL1":"80","CPU_PL1Minimum":"10","CPU_PL1Maximum":"80","CPU_PL2":"80","CPU_PL2Minimum":"10","CPU_PL2Maximum":"80","CPU_PL4":"165","CPU_PL4Minimum":"10","CPU_PL4Maximum":"165","Password":"test-secret-must-not-escape"}'
Check 'replay labels service cache and never manufactures hardware evidence' {
 $r=Get-GcuReadOnlyState -StatusJson $fixture
 Assert ($r.inputKind -ceq 'offline_replay'); Assert ($r.service.code -ceq 'replayed_status')
 Assert ($r.service.modeName -ceq 'Gaming'); Assert ($r.service.currentProfileIndex -eq 1)
 Assert ($r.service.fields.CPU_PL1 -eq 80); Assert ($r.service.fields.CPU_PL4 -eq 165)
 Assert ($r.service.fields.TurboProfileIndex -eq 4)
 Assert (-not $r.service.queryAttempted); Assert ($null -eq $r.service.authenticated)
 Assert ($null -eq $r.service.receivedAtUtc); Assert ($null -eq $r.service.retained)
 Assert ($r.service.stateSource -ceq 'official_service_cached_profile')
 Assert ($r.firmware.status -ceq 'not_collected'); Assert ($null -eq $r.firmware.values)
 Assert (-not $r.hardwareVerified); Assert (-not $r.writable); Assert (-not $r.recoveryConfirmed)
 Assert (($r|ConvertTo-Json -Depth 8) -notmatch 'Password|test-secret-must-not-escape')
}
Check 'each mode selects its own index without guessing the profile name' {
 foreach($case in @(@{Mode=0;Name='Office';Index=0},@{Mode=1;Name='Gaming';Index=1},@{Mode=2;Name='Turbo';Index=4})){
  $r=Get-GcuReadOnlyState -StatusJson ($fixture.Replace('"OperatingMode":"1"',('"OperatingMode":"'+$case.Mode+'"')))
  Assert ($r.service.modeName -ceq $case.Name); Assert ($r.service.currentProfileIndex -eq $case.Index)
 }
}
Check 'missing fields and explicit null stay unknown on a later replay' {
 $null=Get-GcuReadOnlyState -StatusJson $fixture
 $r=Get-GcuReadOnlyState -StatusJson '{"OperatingMode":1,"GamingProfileIndex":null,"CPU_PL1":0}'
 Assert ($r.service.code -ceq 'partial_status'); Assert ($null -eq $r.service.currentProfileIndex)
 Assert ($null -eq $r.service.fields.CPU_PL2); Assert ($r.service.fields.CPU_PL1 -eq 0)
}
Check 'invalid profile indices are not reported as a selected profile' {
 foreach($value in @('-1','5')){
  $r=Get-GcuReadOnlyState -StatusJson ('{"OperatingMode":1,"GamingProfileIndex":'+$value+'}')
  Assert ($r.service.code -ceq 'invalid_cached_state'); Assert ($null -eq $r.service.currentProfileIndex)
 }
}
Check 'malformed input returns fixed error without body or a false mode' {
 foreach($json in @('{','[]','{"OperatingMode":3}','{"OperatingMode":true}','{"OperatingMode":1,"CPU_PL1":"test-secret-must-not-escape"}')){
  $r=Get-GcuReadOnlyState -StatusJson $json
  Assert ($r.service.code -ceq 'invalid_status'); Assert ($null -eq $r.service.modeName)
  Assert (($r|ConvertTo-Json -Depth 8) -notmatch 'test-secret-must-not-escape')
 }
}
Check 'failed live preflight leaves all states unknown without querying' {
 $b=@{IsAdministrator={return $false};QueryStatus={throw 'must not query'}}
 $r=Get-GcuReadOnlyState -Boundary $b
 Assert ($r.inputKind -ceq 'service_query'); Assert ($r.service.code -ceq 'requires_admin')
 Assert (-not $r.service.queryAttempted); Assert ($null -eq $r.service.currentProfileIndex)
 Assert ($r.firmware.status -ceq 'not_collected')
}
Check 'query projection preserves service timestamp but no hardware guarantee' {
 $state=[pscustomobject]@{code='partial_status';queryAttempted=$true;authenticated=$true;queryHandshakeCompleted=$true;OperatingMode=0;OfficeProfileIndex=2;receivedAtUtc='2026-11-23T00:00:00Z';retained=$false;CPU_PL1=75;Password='test-secret-must-not-escape'}
 $r=ConvertTo-GcuReadOnlyReport -State $state
 Assert ($r.service.currentProfileIndex -eq 2); Assert ($r.service.receivedAtUtc -ceq '2026-11-23T00:00:00Z')
 Assert ($r.service.queryAttempted); Assert (-not $r.hardwareVerified)
 Assert (($r|ConvertTo-Json -Depth 8) -notmatch 'Password|test-secret-must-not-escape')
}
Check 'replay includes control fields without granting hardware or write evidence' {
 $r=Get-GcuReadOnlyState -StatusJson ($fixture.Replace('}',',"ProfileName":"Mode1_Profile1","CPU_AmdSPL":"35","CPU_AmdSPPT":45}'))
 Assert ($r.service.fields.ProfileName -ceq 'Mode1_Profile1'); Assert ($r.service.fields.CPU_AmdSPL -eq 35); Assert ($r.service.fields.CPU_AmdSPPT -eq 45)
 Assert ($r.service.fields.CPU_AmdSPL -is [int]); Assert ($r.service.fields.CPU_AmdSPPT -is [int])
 Assert $r.service.fieldsComplete; Assert $r.service.controlFieldsComplete; Assert ($r.service.code -ceq 'replayed_status')
 Assert (-not $r.hardwareVerified); Assert (-not $r.writable); Assert (-not $r.recoveryConfirmed)
 Assert (-not $r.service.requestCorrelated); Assert (-not $r.service.hardwareFreshnessConfirmed)
}
Check 'historical reports retain legacy completeness and unknown control fields' {
 $r=Get-GcuReadOnlyState -StatusJson ($fixture.Replace('}',',"Name":"Mode1_Profile1","CustomizeName":"Profile-1","Activated":true}'))
 Assert $r.service.fieldsComplete; Assert ($r.service.code -ceq 'replayed_status'); Assert ($r.service.controlFieldsComplete -ceq $false)
 foreach($name in @('ProfileName','CPU_AmdSPL','CPU_AmdSPPT')){Assert ($r.service.fields.Contains($name)); Assert ($null -eq $r.service.fields[$name])}
 Assert (-not $r.service.fields.Contains('Name')); Assert (-not $r.service.fields.Contains('Activated'))
}
Check 'each missing or null control field is incomplete without changing legacy status' {
 foreach($name in @('ProfileName','CPU_AmdSPL','CPU_AmdSPPT')){
  foreach($explicitNull in @($false,$true)){
   $payload=$fixture|ConvertFrom-Json -AsHashtable
   $payload.ProfileName='Mode1_Profile1'; $payload.CPU_AmdSPL=35; $payload.CPU_AmdSPPT=45
   if($explicitNull){$payload[$name]=$null}else{$payload.Remove($name)}
   $r=Get-GcuReadOnlyState -StatusJson ($payload|ConvertTo-Json -Compress)
   Assert ($null -eq $r.service.fields[$name]); Assert ($r.service.controlFieldsComplete -ceq $false)
   Assert $r.service.fieldsComplete; Assert ($r.service.code -ceq 'replayed_status')
  }
 }
}
Check 'control completeness is independent from legacy fields and target values' {
 $r=Get-GcuReadOnlyState -StatusJson '{"OperatingMode":1,"ProfileName":"","CPU_AmdSPL":-1,"CPU_AmdSPPT":-2}'
 Assert ($r.service.fields.ProfileName -ceq ''); Assert $r.service.controlFieldsComplete
 Assert (-not $r.service.fieldsComplete); Assert ($r.service.code -ceq 'partial_status'); Assert (-not $r.writable)
}
Check 'mistyped control fields invalidate the frame without leaking raw values' {
 foreach($fragment in @('"ProfileName":42','"ProfileName":{"Name":"test-secret-must-not-escape"}','"CPU_AmdSPL":"35.0"','"CPU_AmdSPPT":true')){
  $r=Get-GcuReadOnlyState -StatusJson ($fixture.Replace('}',(','+$fragment+'}')))
  Assert ($r.service.code -ceq 'invalid_status'); Assert (-not $r.service.fieldsComplete); Assert ($r.service.controlFieldsComplete -ceq $false)
  Assert (($r|ConvertTo-Json -Depth 8) -notmatch 'test-secret-must-not-escape|Password')
 }
}
Write-Output ("Read-only tests: {0} passed, {1} failed" -f $script:passed,$script:failed)
if($script:failed){exit 1}
