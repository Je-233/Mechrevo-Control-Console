. (Join-Path $PSScriptRoot 'TestSupport.ps1')
$implementation=Join-Path $PSScriptRoot 'ProfileSnapshot.ps1'
if(Test-Path -LiteralPath $implementation){. $implementation}
Check 'snapshot preserves exact bytes and hashes' {
    $bytes=Bytes (Profile); $s=ConvertFrom-GcuProfileBytes $bytes (Bytes 'mode-baseline')
    Assert ([Convert]::ToBase64String($s.profileBytes) -ceq [Convert]::ToBase64String($bytes))
    Assert ($s.profileSha256 -ceq [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)))
    Assert ($s.name -ceq 'Mode1_Profile1'); Assert ($s.amdSpl -eq 55)
}
Check 'applied accepts exactly PL1 80 to 75' {
    $r=Compare-GcuProfileSnapshot (Snapshot) (Snapshot 75) Applied
    Assert $r.matched; Assert ($r.differences.Count -eq 0)
    Assert (-not (Compare-GcuProfileSnapshot (Snapshot) (Snapshot) Applied).matched)
}
Check 'accepted lowercase phase uses application rules' {
    Assert (-not (Compare-GcuProfileSnapshot (Snapshot) (Snapshot) applied).matched)
    Assert (Compare-GcuProfileSnapshot (Snapshot) (Snapshot 75) applied).matched
}
Check 'restored requires full original semantic state' {
    Assert (Compare-GcuProfileSnapshot (Snapshot) (Snapshot) Restored).matched
    Assert (-not (Compare-GcuProfileSnapshot (Snapshot) (Snapshot 75) Restored).matched)
}
Check 'object ordering whitespace and equivalent numbers are ignored' {
    $json=(Profile).Replace('"PL1":80','"PL1":8.0e1').Replace('"GPU":{"Offset":0},"FAN":[1,2]','"FAN":[1,2],"GPU":{"Offset":-0.0}')
    $s=ConvertFrom-GcuProfileBytes (Bytes ("`n"+$json+"`n")) (Bytes 'mode-baseline')
    Assert (Compare-GcuProfileSnapshot (Snapshot) $s Restored).matched
}
Check 'all fields arrays types and field presence participate' {
    foreach($pair in @(@('"Offset":0','"Offset":1'),@('[1,2]','[2,1]'),@('"Enabled":true','"Enabled":1'),@('"MEM":null','"MEM":{}'),@('"MEM":null','"extra":null'),@('"Activated":true','"Activated":false'))){
        $s=ConvertFrom-GcuProfileBytes (Bytes ((Profile 75).Replace($pair[0],$pair[1]))) (Bytes 'mode-baseline')
        Assert (-not (Compare-GcuProfileSnapshot (Snapshot) $s Applied).matched)
    }
}
Check 'unknown numeric fields retain arbitrary decimal precision' {
    $a=ConvertFrom-GcuProfileBytes (Bytes ((Profile).Replace('"MEM":null','"MEM":1.000000000000000000000000000001'))) (Bytes 'mode-baseline')
    $b=ConvertFrom-GcuProfileBytes (Bytes ((Profile).Replace('"MEM":null','"MEM":1.000000000000000000000000000002'))) (Bytes 'mode-baseline')
    $r=Compare-GcuProfileSnapshot $a $b Restored
    Assert (-not $r.matched); Assert ('/MEM' -cin $r.differences)
}
Check 'duplicate properties including nested escaped names are rejected' {
    foreach($json in @((Profile).Replace('"PL1":80','"PL1":80,"PL1":75'),(Profile).Replace('"MEM":null','"MEM":null,"\u004dEM":0'))){
        Assert-Rejected {ConvertFrom-GcuProfileBytes (Bytes $json) (Bytes 'mode-baseline')}
    }
}
Check 'invalid JSON missing fields and wrong types are rejected' {
    foreach($json in @('{','[]',(Profile).Replace('"PL1":80,',''),(Profile).Replace('"PL1":80','"PL1":"80"'),(Profile).Replace('"PL1":80','"PL1":80.5'),(Profile).Replace('"AmdSPL":55','"AmdSPL":true'),(Profile).Replace('"MEM":null','"MEM":NaN'))){
        Assert-Rejected {ConvertFrom-GcuProfileBytes (Bytes $json) (Bytes 'mode-baseline')}
    }
}
Check 'invalid UTF8 bytes are rejected' {Assert-Rejected {ConvertFrom-GcuProfileBytes ([byte[]]@(255,254,255)) (Bytes 'mode-baseline')}}
Check 'required integer values cannot be rounded into eligibility' {
    Assert-Rejected {ConvertFrom-GcuProfileBytes (Bytes ((Profile).Replace('"PL1":80','"PL1":80.000000000000000000000000000001'))) (Bytes 'mode-baseline')}
}
Check 'MainOption comparison uses original bytes' {
    $s=ConvertFrom-GcuProfileBytes (Bytes (Profile)) (Bytes 'mode-baseline ')
    $r=Compare-GcuProfileSnapshot (Snapshot) $s Restored
    Assert (-not $r.matched); Assert ('MainOption:sha256' -cin $r.differences)
}
Check 'unsupported baseline never accepts an application' {
    foreach($json in @((Profile 70),(Profile).Replace('"Activated":true','"Activated":false'),(Profile).Replace('"AmdSPL":55','"AmdSPL":56'),(Profile).Replace('Mode1_Profile1','Mode1_Profile2'))){
        $s=ConvertFrom-GcuProfileBytes (Bytes $json) (Bytes 'mode-baseline')
        Assert (-not (Compare-GcuProfileSnapshot $s (Snapshot 75) Applied).matched)
    }
}
Check 'difference paths use unambiguous JSON Pointer escaping' {
    $s=ConvertFrom-GcuProfileBytes (Bytes ((Profile).Replace('"MEM":null','"MEM":null,"x/y~z":1'))) (Bytes 'mode-baseline')
    Assert ('/x~1y~0z' -cin (Compare-GcuProfileSnapshot (Snapshot) $s Restored).differences)
}
Finish-Tests
