# Dot-sourcing only defines the pure boundary coordinator.
function Invoke-GcuOffsetProbeCore {
 param([Parameter(Mandatory)][hashtable]$Boundary, [switch]$CpuPl)
 $ErrorActionPreference='Stop'
 $fields=@('GamingProfileIndex','OfficeProfileIndex','TurboProfileIndex','GPU_CoreClockOffset','GPU_CoreClockOffsetMaximum','GPU_CoreClockOffsetMinimum')
 $controlFields=@('ProfileName','CPU_AmdSPL','CPU_AmdSPPT')
 if($CpuPl){$fields=@('GamingProfileIndex','OfficeProfileIndex','TurboProfileIndex','CPU_PL1','CPU_PL1Maximum','CPU_PL1Minimum','CPU_PL2','CPU_PL2Maximum','CPU_PL2Minimum','CPU_PL4','CPU_PL4Maximum','CPU_PL4Minimum')}
 $result=[ordered]@{schemaVersion=1;code='unconfigured';queryAttempted=$false;authenticated=$false;queryHandshakeCompleted=$false;stateSource='official_service_cached_profile';hardwareVerified=$false;writable=$false;OperatingMode=$null}
 if($CpuPl){$result.schemaVersion=2;$result['receivedAtUtc']=$null;$result['retained']=$null;foreach($field in $controlFields){$result[$field]=$null}}
 foreach($field in $fields){$result[$field]=$null}
 $failureCode='unexpected_error';$images=$null;$username=$null;$password=$null
 try {
  if(-not (& $Boundary.IsAdministrator)){$result.code='requires_admin';return [pscustomobject]$result}
  $failureCode='source_mismatch';$manifest=Get-GcuSourceManifest;$images=@{}
  foreach($spec in $manifest.Values){
   $image=& $Boundary.ReadSource $spec
   if(-not [StringComparer]::OrdinalIgnoreCase.Equals($image.Path,$spec.Path) -or $image.Hash -cne $spec.Hash -or ($null -ne $spec.Version -and $image.Version -cne $spec.Version)){$result.code='source_mismatch';return [pscustomobject]$result}
   $images[$spec.Role]=$image
  }
  $failureCode='service_unavailable';$gate=Get-GcuSessionGate (& $Boundary.ReadSession) $manifest
  if($gate.Code -cne 'ok'){$result.code=$gate.Code;return [pscustomobject]$result}
  $failureCode='branch_mismatch';$registry=& $Boundary.ReadRegistry
  if($registry.View -cne 'Registry64' -or $registry.CustomizeTarget -ne 17 -or $registry.AppType -ne 1){$result.code='branch_mismatch';return [pscustomobject]$result}
  $failureCode='source_mismatch';$activeIds=[Collections.Generic.List[string]]::new();$serviceId=$null
  foreach($role in $gate.ClientRoles){
   $spec=$manifest[$role];$literal=& $Boundary.ReadLiteral $images[$role] $spec.ClientToken
   if([string]::IsNullOrEmpty($literal)){throw 'source_mismatch'}
   $id=$literal+$spec.Suffix;$activeIds.Add($id);if($role -ceq 'Service'){$serviceId=$id}
  }
  $tokens=@(@(0x70000D27,0x70000D47,0x70000D6F),@(0x70000DAD,0x70000DC7,0x70000DE9),@(0x70000E21,0x70000E43,0x70000E6D),@(0x70000EAD,0x70000EBB,0x70000ED1),@(0x70000EEB,0x70000EFF,0x70000F1B),@(0x70000F3B,0x70000F49,0x70000F5F))
  $registeredIds=[string[]]@($tokens|ForEach-Object {& $Boundary.ReadLiteral $images.Bridge $_[0]})
  if($registeredIds.Count -ne 6 -or ($registeredIds|Where-Object {[string]::IsNullOrEmpty($_)})){throw 'source_mismatch'}
  $selected=Select-GcuIdentity $registeredIds $activeIds.ToArray() $serviceId
  if($selected -lt 0){$result.code='client_conflict';return [pscustomobject]$result}
  $failureCode='service_unavailable';$fresh=Get-GcuSessionGate (& $Boundary.ReadSession) $manifest
  if($fresh.Code -cne 'ok'){$result.code=$fresh.Code;return [pscustomobject]$result}
  if(-not [StringComparer]::Ordinal.Equals($gate.EndpointKey,$fresh.EndpointKey)){$result.code='client_conflict';return [pscustomobject]$result}
  $failureCode='source_mismatch';$username=& $Boundary.ReadLiteral $images.Bridge $tokens[$selected][1];$password=& $Boundary.ReadLiteral $images.Bridge $tokens[$selected][2]
  if([string]::IsNullOrEmpty($username) -or [string]::IsNullOrEmpty($password)){throw 'source_mismatch'}
  $failureCode='query_failed';$result.queryAttempted=$true
  $reply=& $Boundary.QueryStatus $registeredIds[$selected] $username $password
  $username=$null;$password=$null
  $result.authenticated=$reply.Authenticated -eq $true;$result.queryHandshakeCompleted=$reply.QueryHandshakeCompleted -eq $true
  if($CpuPl){$result.receivedAtUtc=$reply.ReceivedAtUtc;$result.retained=$reply.Retained}
  if(-not $result.authenticated -or -not $result.queryHandshakeCompleted -or $reply.Retained -ne $false -or $null -eq $reply.OperatingMode){$result.code='query_unconfirmed';return [pscustomobject]$result}
  $result.OperatingMode=$reply.OperatingMode;$complete=$true
  foreach($field in $fields){$result[$field]=$reply.$field;if($null -eq $reply.$field){$complete=$false}}
  if($CpuPl){foreach($field in $controlFields){$result[$field]=$reply.$field}}
  $result.code=if($complete){'cached_status_received'}else{'partial_status'}
 } catch {$result.code=$failureCode} finally {$username=$null;$password=$null;$images=$null}
 return [pscustomobject]$result
}
