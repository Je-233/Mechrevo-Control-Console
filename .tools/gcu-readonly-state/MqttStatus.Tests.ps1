$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot 'MqttStatus.ps1'
if (Test-Path -LiteralPath $source) { . $source }
$script:passed = 0; $script:failed = 0
function Check($Name, [scriptblock]$Body) {
    try { & $Body; $script:passed++; Write-Output "PASS $Name" }
    catch { $script:failed++; Write-Output ("FAIL {0}: {1}" -f $Name, $_.Exception.Message) }
}
function Assert($Condition) { if (-not $Condition) { throw 'Assertion failed' } }
function EqualHex($Actual, [string]$Expected) { Assert ([BitConverter]::ToString([byte[]]$Actual).Replace('-', ' ') -ceq $Expected) }
function Reject([scriptblock]$Body) { $caught=$false; try { & $Body | Out-Null } catch { if ($_.Exception.Message -notlike 'MQTT *') { throw }; $caught=$true }; Assert $caught }
function Parse([byte[]]$Bytes) {
    $stream=[IO.MemoryStream]::new($Bytes, $false)
    try { Read-GcuMqttFrame $stream ([Diagnostics.Stopwatch]::StartNew()) } finally { $stream.Dispose() }
}
function StatusFrame([string]$Json, [byte]$Header=0x30, [string]$Topic='Fan/Status') {
    Parse (New-GcuMqttPacket $Header ([byte[]]((ConvertTo-GcuMqttString $Topic) + [Text.Encoding]::UTF8.GetBytes($Json))))
}
Check 'UTF8 byte length' { EqualHex (ConvertTo-GcuMqttString '猫') '00 03 E7 8C AB' }
Check 'CONNECT exact flags and fake fields' {
    EqualHex (New-GcuConnectPacket 'id' 'u' 'p') '10 14 00 04 4D 51 54 54 04 C2 00 3C 00 02 69 64 00 01 75 00 01 70'
}
Check 'remaining length 128' {
    $p=New-GcuMqttPacket 0x10 ([byte[]]::new(128)); EqualHex $p[0..2] '10 80 01'; Assert ($p.Length -eq 131)
}
Check 'UTF8 field rejects oversize and null character' {
    Reject { ConvertTo-GcuMqttString ('a'*65536) }; Reject { ConvertTo-GcuMqttString ("a"+[char]0) }
}
Check 'CONNACK success and refusal' {
    Assert ((Parse ([byte[]]@(0x20,2,0,0))).Code -eq 0); Assert ((Parse ([byte[]]@(0x20,2,0,4))).Code -eq 4)
}
Check 'CONNACK rejects session-present and invalid code' {
    Reject { Parse ([byte[]]@(0x20,2,1,0)) }; Reject { Parse ([byte[]]@(0x20,2,0,6)) }
}
Check 'SUBACK only packet one and granted QoS zero' {
    $f=Parse ([byte[]]@(0x90,3,0,1,0)); Assert ($f.Kind -ceq 'Suback'); Assert ($f.Code -eq 0)
    Assert ((Parse ([byte[]]@(0x90,3,0,1,128))).Code -eq 128)
    Reject { Parse ([byte[]]@(0x90,3,0,2,0)) }; Reject { Parse ([byte[]]@(0x90,3,0,1,1)) }
}
Check 'PUBREC and PUBCOMP packet two' {
    Assert ((Parse ([byte[]]@(0x50,2,0,2))).Kind -ceq 'Pubrec'); Assert ((Parse ([byte[]]@(0x70,2,0,2))).Kind -ceq 'Pubcomp')
    Reject { Parse ([byte[]]@(0x50,2,0,3)) }; Reject { Parse ([byte[]]@(0x70,1,2)) }
}
Check 'fixed header allowlist' {
    foreach($header in @(0xD0,0x40,0x62,0x32,0x38,0x21,0x51,0x71,0x91)) { Reject { Parse ([byte[]]@($header,0)) } }
}
Check 'remaining length rejects noncanonical and overflow' {
    Reject { Parse ([byte[]]@(0x20,0x82,0,0,0)) }; Reject { Parse ([byte[]]@(0x20,128,128,128,128)) }
    Reject { Parse ([byte[]]@(0x30,129,128,4)) }
}
Check 'truncated frame rejected' { Reject { Parse ([byte[]]@(0x20,2,0)) }; Reject { Parse ([byte[]]@(0x20)) } }
Check 'single exact subscription after accepted CONNACK' {
    $s=Get-GcuMqttStep 'Connack' (Parse ([byte[]]@(0x20,2,0,0))); Assert ($s.Phase -ceq 'Suback')
    EqualHex $s.Packet '82 0F 00 01 00 0A 46 61 6E 2F 53 74 61 74 75 73 00'
    Reject { Get-GcuMqttStep 'Connack' (Parse ([byte[]]@(0x20,2,0,4))) }
}
Check 'single exact QoS2 GETSTATUS after SUBACK' {
    $s=Get-GcuMqttStep 'Suback' (Parse ([byte[]]@(0x90,3,0,1,0))); Assert ($s.Phase -ceq 'Pubrec')
    EqualHex $s.Packet '34 25 00 0B 46 61 6E 2F 43 6F 6E 74 72 6F 6C 00 02 7B 22 41 63 74 69 6F 6E 22 3A 22 47 45 54 53 54 41 54 55 53 22 7D'
    Reject { Get-GcuMqttStep 'Suback' (Parse ([byte[]]@(0x90,3,0,1,128))) }
}
Check 'QoS2 completion and duplicate PUBREC' {
    $rec=Parse ([byte[]]@(0x50,2,0,2)); $s=Get-GcuMqttStep 'Pubrec' $rec; Assert ($s.Phase -ceq 'Pubcomp'); EqualHex $s.Packet '62 02 00 02'
    $dup=Get-GcuMqttStep 'Pubcomp' $rec; Assert ($dup.Phase -ceq 'Pubcomp'); EqualHex $dup.Packet '62 02 00 02'
    $done=Get-GcuMqttStep 'Pubcomp' (Parse ([byte[]]@(0x70,2,0,2))); Assert ($done.Phase -ceq 'Status'); Assert ($null -eq $done.Packet)
}
Check 'unexpected stage stops' {
    Reject { Get-GcuMqttStep 'Connack' (Parse ([byte[]]@(0x90,3,0,1,0))) }
    Reject { Get-GcuMqttStep 'Pubrec' (Parse ([byte[]]@(0x70,2,0,2))) }
    Reject { Get-GcuMqttStep 'Status' (Parse ([byte[]]@(0x50,2,0,2))) }
}
Check 'status before SUBACK cannot trigger or satisfy query' {
    $f=StatusFrame '{"OperatingMode":1}'; $s=Get-GcuMqttStep 'Suback' $f
    Assert ($s.Phase -ceq 'Suback'); Assert ($null -eq $s.Packet); Assert (-not $s.RecordStatus)
    Reject { Get-GcuMqttStep 'Connack' $f }
    $early=Get-GcuMqttStep 'Pubrec' $f; Assert $early.RecordStatus; Assert $early.UsableStatus; Assert ($early.Phase -ceq 'Pubrec')
}
Check 'retained or null mode cannot complete query' {
    $cached=StatusFrame '{"OperatingMode":1}' 0x31
    foreach($phase in @('Suback','Pubrec','Pubcomp','Status')) { $s=Get-GcuMqttStep $phase $cached; Assert $s.RecordStatus; Assert (-not $s.UsableStatus) }
    foreach($phase in @('Pubrec','Pubcomp','Status')) { $s=Get-GcuMqttStep $phase (StatusFrame '{"OperatingMode":null}'); Assert $s.RecordStatus; Assert (-not $s.UsableStatus) }
    foreach($mode in @(0,1,2)) { $s=Get-GcuMqttStep 'Pubcomp' (StatusFrame ('{"OperatingMode":'+$mode+'}')); Assert $s.UsableStatus; Assert ($s.Phase -ceq 'Pubcomp') }
}
Check 'status whitelist and retained metadata' {
    $f=StatusFrame '{"OperatingMode":1,"FanBoostEnable":true,"Password":"test-only","Other":{"Secret":5}}' 0x31
    Assert ($f.OperatingMode -eq 1); Assert ($f.FanBoostEnable -eq $true); Assert $f.Retained; Assert ($f.ReceivedAtUtc -is [DateTimeOffset])
    Assert (($f.PSObject.Properties.Name | Sort-Object) -join ',' -ceq 'FanBoostEnable,Kind,OperatingMode,ReceivedAtUtc,Retained')
    Assert (($f | ConvertTo-Json -Compress) -notmatch 'Password|Secret|test-only')
}
Check 'mode zero and two plus optional boost' {
    foreach($mode in @(0,2)) { $f=StatusFrame ('{"OperatingMode":'+$mode+'}'); Assert ($f.OperatingMode -eq $mode); Assert (-not $f.Retained); Assert ($null -eq $f.PSObject.Properties['FanBoostEnable']) }
    Assert ((StatusFrame '{"OperatingMode":"0","FanBoostEnable":0}').FanBoostEnable -eq $false)
    Assert ($null -eq (StatusFrame '{"OperatingMode":null,"FanBoostEnable":null}').OperatingMode)
}
Check 'optional Int32 status fields preserve original names and boundaries' {
    $fields=@('GamingProfileIndex','OfficeProfileIndex','TurboProfileIndex','GPU_CoreClockOffset','GPU_CoreClockOffsetMaximum','GPU_CoreClockOffsetMinimum')
    foreach ($value in @([int]::MinValue,-1,0,1,[int]::MaxValue)) {
        $payload=[ordered]@{OperatingMode=1;Password='test-only-secret';Other=@{Secret='test-only-secret'}}
        foreach ($name in $fields) { $payload[$name]=$value }
        $f=StatusFrame ($payload | ConvertTo-Json -Compress)
        foreach ($name in $fields) { Assert ($f.PSObject.Properties.Name -ccontains $name); Assert ($f.$name -is [int]); Assert ($f.$name -eq $value) }
        $expected=@('Kind','OperatingMode','ReceivedAtUtc','Retained')+$fields
        Assert (($f.PSObject.Properties.Name | Sort-Object) -join ',' -ceq ($expected | Sort-Object) -join ',')
        Assert (($f | ConvertTo-Json -Compress) -notmatch 'Password|Secret|test-only-secret')
    }
}
Check 'CPU PL and AMD fields preserve Int32 values and official decimal strings' {
    $fields=@('CPU_PL1','CPU_PL1Maximum','CPU_PL1Minimum','CPU_PL2','CPU_PL2Maximum','CPU_PL2Minimum','CPU_PL4','CPU_PL4Maximum','CPU_PL4Minimum','CPU_AmdSPL','CPU_AmdSPPT')
    foreach ($value in @([int]::MinValue,-1,0,1,[int]::MaxValue)) {
        $payload=[ordered]@{OperatingMode=1;Password='test-only-secret';Other=@{Secret='test-only-secret'}}
        foreach ($name in $fields) { $payload[$name]=$value }
        $f=StatusFrame ($payload | ConvertTo-Json -Compress)
        foreach ($name in $fields) { Assert ($f.PSObject.Properties.Name -ccontains $name); Assert ($f.$name -is [int]); Assert ($f.$name -eq $value) }
        Assert (($f | ConvertTo-Json -Compress) -notmatch 'Password|Secret|test-only-secret')
    }
    $payload=[ordered]@{OperatingMode='1'}
    foreach ($name in $fields) { $payload[$name]='+001' }
    $f=StatusFrame ($payload | ConvertTo-Json -Compress)
    foreach ($name in $fields) { Assert ($f.$name -is [int]); Assert ($f.$name -eq 1) }
}
Check 'CPU PL and AMD optional integers distinguish absent and null and reject invalid types' {
    $fields=@('CPU_PL1','CPU_PL1Maximum','CPU_PL1Minimum','CPU_PL2','CPU_PL2Maximum','CPU_PL2Minimum','CPU_PL4','CPU_PL4Maximum','CPU_PL4Minimum','CPU_AmdSPL','CPU_AmdSPPT')
    $absent=StatusFrame '{"OperatingMode":0}'
    $payload=[ordered]@{OperatingMode=0}
    foreach ($name in $fields) { Assert ($null -eq $absent.PSObject.Properties[$name]); $payload[$name]=$null }
    $nullFrame=StatusFrame ($payload | ConvertTo-Json -Compress)
    foreach ($name in $fields) { Assert ($null -ne $nullFrame.PSObject.Properties[$name]); Assert ($null -eq $nullFrame.$name) }
    foreach ($name in $fields) {
        foreach ($invalid in @('"1.0"','"1e0"','" 1"','"1 "','"test-only-secret"','1.5','1.0','1e0','2147483648','true','false','[]','{}')) {
            Reject { StatusFrame ('{"OperatingMode":1,"Password":"test-only-secret","'+$name+'":'+$invalid+'}') }
        }
    }
}
Check 'official RamFan1p5 string integer status fixture' {
    $f=StatusFrame '{"OperatingMode":"1","GamingProfileIndex":"0","OfficeProfileIndex":"1","TurboProfileIndex":"4","GPU_CoreClockOffset":"125","GPU_CoreClockOffsetMaximum":"200","GPU_CoreClockOffsetMinimum":"0"}'
    $expected=[ordered]@{GamingProfileIndex=0;OfficeProfileIndex=1;TurboProfileIndex=4;GPU_CoreClockOffset=125;GPU_CoreClockOffsetMaximum=200;GPU_CoreClockOffsetMinimum=0}
    foreach ($name in $expected.Keys) { Assert ($f.PSObject.Properties.Name -ccontains $name); Assert ($f.$name -is [int]); Assert ($f.$name -eq $expected[$name]) }
}
Check 'ProfileName preserves supplied strings and null without inventing a name' {
    foreach($name in @('Mode1_Profile1','自定义档案','')) {
        $f=StatusFrame (@{OperatingMode=1;ProfileName=$name;Name='not-a-source';CustomizeName='not-a-source'} | ConvertTo-Json -Compress)
        Assert ($f.ProfileName -is [string]); Assert ($f.ProfileName -ceq $name)
        Assert ($null -eq $f.PSObject.Properties['Name']); Assert ($null -eq $f.PSObject.Properties['CustomizeName'])
    }
    $f=StatusFrame '{"OperatingMode":1,"ProfileName":null}'
    Assert ($null -ne $f.PSObject.Properties['ProfileName']); Assert ($null -eq $f.ProfileName)
    $f=StatusFrame '{"OperatingMode":1,"GamingProfileIndex":0,"Name":"Mode1_Profile1","CustomizeName":"Profile-1"}'
    Assert ($null -eq $f.PSObject.Properties['ProfileName'])
}
Check 'ProfileName rejects non-string values instead of coercing them' {
    foreach($invalid in @('0','1.0','true','false','[]','["Mode1_Profile1"]','{}','{"Name":"Mode1_Profile1"}')) {
        Reject { StatusFrame ('{"OperatingMode":1,"ProfileName":'+$invalid+'}') }
    }
}
Check 'ProfileName keeps a date-shaped JSON string verbatim' {
    $f=StatusFrame '{"OperatingMode":1,"ProfileName":"2026-12-04T00:00:00Z"}'
    Assert ($f.ProfileName -is [string]); Assert ($f.ProfileName -ceq '2026-12-04T00:00:00Z')
}
Check 'decimal integer strings use invariant signs and Int32 boundaries' {
    $previousCulture=[Threading.Thread]::CurrentThread.CurrentCulture
    $culture=[Globalization.CultureInfo]::InvariantCulture.Clone(); $culture.NumberFormat.NegativeSign='~'; $culture.NumberFormat.PositiveSign='!'
    try {
        [Threading.Thread]::CurrentThread.CurrentCulture=$culture
        foreach ($text in @('-2147483648','2147483647','-1','0','+1','001')) {
            $payload=[ordered]@{OperatingMode=1}
            $expected=[int]::Parse($text,[Globalization.NumberStyles]::AllowLeadingSign,[Globalization.CultureInfo]::InvariantCulture)
            foreach ($name in @('GamingProfileIndex','OfficeProfileIndex','TurboProfileIndex','GPU_CoreClockOffset','GPU_CoreClockOffsetMaximum','GPU_CoreClockOffsetMinimum','CPU_AmdSPL','CPU_AmdSPPT')) { $payload[$name]=$text }
            $f=StatusFrame ($payload | ConvertTo-Json -Compress)
            foreach ($name in $payload.Keys | Where-Object { $_ -cne 'OperatingMode' }) { Assert ($f.$name -is [int]); Assert ($f.$name -eq $expected) }
        }
    } finally { [Threading.Thread]::CurrentThread.CurrentCulture=$previousCulture }
}
Check 'optional integers distinguish absent and explicit null' {
    $fields=@('GamingProfileIndex','OfficeProfileIndex','TurboProfileIndex','GPU_CoreClockOffset','GPU_CoreClockOffsetMaximum','GPU_CoreClockOffsetMinimum')
    $absent=StatusFrame '{"OperatingMode":0,"FanBoostEnable":false}'
    $payload=[ordered]@{OperatingMode=0}
    foreach ($name in $fields) { Assert ($null -eq $absent.PSObject.Properties[$name]); $payload[$name]=$null }
    $unknown=StatusFrame ($payload | ConvertTo-Json -Compress)
    foreach ($name in $fields) { Assert ($null -ne $unknown.PSObject.Properties[$name]); Assert ($null -eq $unknown.$name) }
}
Check 'invalid optional integers reject the whole frame without raw output' {
    foreach ($name in @('GamingProfileIndex','OfficeProfileIndex','TurboProfileIndex','GPU_CoreClockOffset','GPU_CoreClockOffsetMaximum','GPU_CoreClockOffsetMinimum','CPU_AmdSPL','CPU_AmdSPPT')) {
        foreach ($invalid in @('"1.0"','"1e0"','" 1"','"1 "','"1\t"','"1\n"','"1\u0000"','""','"+"','"-"','"0x10"','"1,000"','"2147483648"','"-2147483649"','"9223372036854775808"','"test-only-secret"','1.5','1.0','1e0','2147483648','-2147483649','9223372036854775808','true','false','[]','[1]','{}','{"value":1}')) {
            $json='{"OperatingMode":1,"Password":"test-only-secret","'+$name+'":'+$invalid+'}'
            $emitted=[Collections.Generic.List[object]]::new(); $caught=$false
            try { StatusFrame $json | ForEach-Object { $emitted.Add($_) } }
            catch { $caught=$true; Assert ($_.Exception.Message -ceq 'MQTT invalid optional integer status') }
            Assert $caught; Assert ($emitted.Count -eq 0)
        }
    }
}
Check 'Invoke status projection replaces cached optional fields without network' {
    $tokens=$null; $errors=$null; $ast=[Management.Automation.Language.Parser]::ParseFile($source,[ref]$tokens,[ref]$errors)
    $invoke=$ast.Find({ param($node) $node -is [Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -ceq 'Invoke-GcuStatusOnce' },$false)
    $initial=$invoke.Body.EndBlock.Statements | Where-Object { $_ -is [Management.Automation.Language.AssignmentStatementAst] -and $_.Left.Extent.Text -ceq '$result' }
    $record=$invoke.Body.Find({ param($node) $node -is [Management.Automation.Language.IfStatementAst] -and $node.Extent.Text.StartsWith('if ($step.RecordStatus ') },$true)
    $returned=$invoke.Body.EndBlock.Statements | Where-Object { $_ -is [Management.Automation.Language.ReturnStatementAst] }
    Assert ($errors.Count -eq 0); Assert ($null -ne $initial); Assert ($null -ne $record); Assert ($null -ne $returned)
    $initialize=[scriptblock]::Create($initial.Extent.Text); $project=[scriptblock]::Create($record.Extent.Text); $finish=[scriptblock]::Create($returned.Extent.Text)
    $fields=@('GamingProfileIndex','OfficeProfileIndex','TurboProfileIndex','GPU_CoreClockOffset','GPU_CoreClockOffsetMaximum','GPU_CoreClockOffsetMinimum','CPU_PL1','CPU_PL1Maximum','CPU_PL1Minimum','CPU_PL2','CPU_PL2Maximum','CPU_PL2Minimum','CPU_PL4','CPU_PL4Maximum','CPU_PL4Minimum','ProfileName','CPU_AmdSPL','CPU_AmdSPPT')
    foreach ($freshJson in @('{"OperatingMode":2}','{"OperatingMode":2,"GamingProfileIndex":null,"OfficeProfileIndex":0,"TurboProfileIndex":null,"GPU_CoreClockOffset":null,"GPU_CoreClockOffsetMaximum":null,"GPU_CoreClockOffsetMinimum":null,"ProfileName":null,"CPU_AmdSPL":null,"CPU_AmdSPPT":null}')) {
        . $initialize; $hasStatus=$false
        $frame=StatusFrame '{"OperatingMode":1,"FanBoostEnable":true,"GamingProfileIndex":11,"OfficeProfileIndex":12,"TurboProfileIndex":13,"GPU_CoreClockOffset":-17,"GPU_CoreClockOffsetMaximum":2147483647,"GPU_CoreClockOffsetMinimum":-2147483648,"CPU_PL1":41,"CPU_PL1Maximum":91,"CPU_PL1Minimum":11,"CPU_PL2":42,"CPU_PL2Maximum":92,"CPU_PL2Minimum":12,"CPU_PL4":43,"CPU_PL4Maximum":93,"CPU_PL4Minimum":13,"ProfileName":"Mode1_Profile1","CPU_AmdSPL":"35","CPU_AmdSPPT":"45","Password":"test-only-secret","Other":{"Secret":1}}' 0x31
        $step=Get-GcuMqttStep 'Suback' $frame; . $project
        $cached=& $finish
        foreach ($name in $fields) { Assert ($cached.PSObject.Properties.Name -ccontains $name); Assert ($cached.$name -eq $frame.$name) }
        Assert ($cached.ProfileName -ceq 'Mode1_Profile1'); Assert ($cached.CPU_AmdSPL -eq 35); Assert ($cached.CPU_AmdSPPT -eq 45)
        Assert $cached.Retained; Assert $cached.FanBoostEnable
        Assert (($cached | ConvertTo-Json -Compress) -notmatch 'Password|Secret|test-only-secret|Kind|Other')
        $frame=StatusFrame $freshJson; $step=Get-GcuMqttStep 'Pubcomp' $frame; . $project
        $fresh=& $finish
        Assert (-not $fresh.Retained); Assert ($fresh.OperatingMode -eq 2); Assert ($fresh.ReceivedAtUtc -eq $frame.ReceivedAtUtc)
        Assert ($null -eq $fresh.PSObject.Properties['FanBoostEnable'])
        foreach ($name in $fields) {
            if ($null -eq $frame.PSObject.Properties[$name]) { Assert ($null -eq $fresh.PSObject.Properties[$name]) }
            else { Assert ($null -ne $fresh.PSObject.Properties[$name]); Assert ($fresh.$name -ceq $frame.$name) }
        }
    }
}
Check 'status rejects wrong topic and malformed JSON shape' {
    Reject { StatusFrame '{"OperatingMode":1}' 0x30 'Fan/Other' }; Reject { StatusFrame '{' }
    foreach($json in @('[]','[{"OperatingMode":1}]','1','{}','{"OperatingMode":[1]}','{"OperatingMode":{"value":1}}','{"OperatingMode":true}','{"OperatingMode":3}','{"OperatingMode":1,"FanBoostEnable":2}')) { Reject { StatusFrame $json } }
}
Check 'invalid UTF8 and topic length rejected' {
    Reject { Parse ([byte[]]@(0x30,4,0,1,255,123)) }; Reject { Parse ([byte[]]@(0x30,2,0,10)) }; Reject { Parse ([byte[]]@(0x30,13,0,10,70,97,110,47,83,116,97,116,117,115,255)) }
}
Check 'adjacent frames consumed individually' {
    $s=[IO.MemoryStream]::new([byte[]]@(0x20,2,0,0,0x50,2,0,2), $false); $clock=[Diagnostics.Stopwatch]::StartNew()
    try { Assert ((Read-GcuMqttFrame $s $clock).Kind -ceq 'Connack'); Assert ($s.Position -eq 4); Assert ((Read-GcuMqttFrame $s $clock).Kind -ceq 'Pubrec'); Assert ($s.Position -eq 8) } finally { $s.Dispose() }
}
Check 'source defines only functions and stays below 200 lines' {
    $tokens=$null; $errors=$null; $ast=[Management.Automation.Language.Parser]::ParseFile($source, [ref]$tokens, [ref]$errors)
    Assert ($errors.Count -eq 0); Assert (@($ast.EndBlock.Statements | Where-Object { $_ -isnot [Management.Automation.Language.FunctionDefinitionAst] }).Count -eq 0)
    Assert ((Get-Content -LiteralPath $source).Count -le 200); Assert ($null -ne (Get-Command Invoke-GcuStatusOnce -ErrorAction Stop))
}
Write-Output ("Memory tests: {0} passed, {1} failed" -f $script:passed, $script:failed)
if ($script:failed -ne 0) { exit 1 }


