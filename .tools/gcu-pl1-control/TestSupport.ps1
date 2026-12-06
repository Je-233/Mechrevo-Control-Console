$ErrorActionPreference='Stop'
$script:passed=0; $script:failed=0
function Check([string]$Name,[scriptblock]$Body){
    try { & $Body; $script:passed++; Write-Output "PASS $Name" }
    catch { $script:failed++; Write-Output ("FAIL {0}: {1}" -f $Name,$_.Exception.Message) }
}
function Assert($Value){if(-not $Value){throw 'assertion failed'}}
function Assert-Rejected([scriptblock]$Body){$caught=$false;try{& $Body|Out-Null}catch{$caught=$true};Assert $caught}
function Bytes([string]$Text){return ,([Text.UTF8Encoding]::new($false,$true).GetBytes($Text))}
function Profile([int]$Pl1=80){return '{"Name":"Mode1_Profile1","Activated":true,"CPU":{"PL1":'+$Pl1+',"PL2":80,"PL4":165,"AmdSPL":55,"AmdSPPT":55,"Enabled":true},"GPU":{"Offset":0},"FAN":[1,2],"MEM":null}'}
function Snapshot([int]$Pl1=80){ConvertFrom-GcuProfileBytes -ProfileBytes (Bytes (Profile $Pl1)) -MainOptionBytes (Bytes 'mode-baseline')}
function Finish-Tests {Write-Output "$script:passed passed, $script:failed failed";if($script:failed){exit 1}}
