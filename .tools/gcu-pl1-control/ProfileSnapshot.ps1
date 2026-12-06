#Requires -Version 7.5
function ConvertFrom-GcuProfileBytes {
    param([Parameter(Mandatory)][byte[]]$ProfileBytes,[Parameter(Mandatory)][AllowEmptyCollection()][byte[]]$MainOptionBytes)
    $json=[Text.UTF8Encoding]::new($false,$true).GetString($ProfileBytes).TrimStart([char]0xFEFF)
    $document=[Text.Json.JsonDocument]::Parse($json)
    try {
        $nodes=[Collections.Generic.Dictionary[string,string]]::new([StringComparer]::Ordinal)
        function Add-ProfileNode($Element,[string]$Path){
            switch ($Element.ValueKind.ToString()) {
                'Object' {
                    $nodes.Add($Path,'object')
                    $names=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
                    foreach($property in $Element.EnumerateObject()){
                        if(-not $names.Add($property.Name)){throw 'Duplicate profile property.'}
                        $key=$property.Name.Replace('~','~0').Replace('/','~1')
                        Add-ProfileNode $property.Value ($Path+'/'+$key)
                    }
                }
                'Array' {
                    $nodes.Add($Path,('array:'+$Element.GetArrayLength()));$index=0
                    foreach($item in $Element.EnumerateArray()){Add-ProfileNode $item ($Path+'/'+$index);$index++}
                }
                'Number' {
                    $match=[regex]::Match($Element.GetRawText(),'\A(-?)([0-9]+)(?:\.([0-9]+))?(?:[eE]([+-]?[0-9]+))?\z')
                    if(-not $match.Success){throw 'Invalid profile number.'}
                    $fraction=$match.Groups[3].Value
                    $digits=($match.Groups[2].Value+$fraction).TrimStart('0')
                    $exponent=[Numerics.BigInteger]::Zero
                    if($match.Groups[4].Success){$exponent=[Numerics.BigInteger]::Parse($match.Groups[4].Value,[Globalization.CultureInfo]::InvariantCulture)}
                    $exponent-=$fraction.Length
                    if($digits.Length -eq 0){$value='0e0'}else{
                        $trimmed=$digits.TrimEnd('0');$exponent+=($digits.Length-$trimmed.Length)
                        $value=$match.Groups[1].Value+$trimmed+'e'+$exponent.ToString([Globalization.CultureInfo]::InvariantCulture)
                    }
                    $nodes.Add($Path,('number:'+$value))
                }
                'String' {$nodes.Add($Path,('string:'+$Element.GetString()))}
                'True' {$nodes.Add($Path,'bool:true')}
                'False' {$nodes.Add($Path,'bool:false')}
                'Null' {$nodes.Add($Path,'null')}
                default {throw 'Unsupported profile value.'}
            }
        }
        Add-ProfileNode $document.RootElement ''
        $root=$document.RootElement
        if($root.ValueKind -ne [Text.Json.JsonValueKind]::Object){throw 'Profile must be an object.'}
        $name=$root.GetProperty('Name');$activated=$root.GetProperty('Activated');$cpu=$root.GetProperty('CPU')
        if($name.ValueKind -ne [Text.Json.JsonValueKind]::String -or $activated.ValueKind -notin @([Text.Json.JsonValueKind]::True,[Text.Json.JsonValueKind]::False) -or $cpu.ValueKind -ne [Text.Json.JsonValueKind]::Object){throw 'Invalid required profile fields.'}
        $values=@{}
        foreach($field in @('PL1','PL2','PL4','AmdSPL','AmdSPPT')){
            $element=$cpu.GetProperty($field);$number=[decimal]0
            if($element.ValueKind -ne [Text.Json.JsonValueKind]::Number -or -not $element.TryGetDecimal([ref]$number) -or [decimal]::Truncate($number) -ne $number -or $number -lt [int]::MinValue -or $number -gt [int]::MaxValue){throw 'Invalid required CPU integer.'}
            $values[$field]=[int]$number
            $integerText=$values[$field].ToString([Globalization.CultureInfo]::InvariantCulture)
            if($values[$field] -eq 0){$exact='number:0e0'}else{
                $coefficient=$integerText.TrimEnd('0')
                $exact='number:'+$coefficient+'e'+($integerText.Length-$coefficient.Length)
            }
            if($nodes['/CPU/'+$field] -cne $exact){throw 'CPU integer precision loss.'}
        }
        return [pscustomobject]@{
            profileBytes=$ProfileBytes.Clone();mainOptionBytes=$MainOptionBytes.Clone()
            profileSha256=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($ProfileBytes))
            mainOptionSha256=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($MainOptionBytes))
            name=$name.GetString();activated=$activated.GetBoolean();pl1=$values.PL1;pl2=$values.PL2;pl4=$values.PL4
            amdSpl=$values.AmdSPL;amdSppt=$values.AmdSPPT;nodes=$nodes
        }
    } finally {$document.Dispose()}
}

function Compare-GcuProfileSnapshot {
    param([Parameter(Mandatory)]$Baseline,[Parameter(Mandatory)]$Current,[Parameter(Mandatory)][ValidateSet('Applied','Restored')][string]$Phase,[ValidateSet(60,75)][int]$ApplyPl1=75)
    $differences=[Collections.Generic.List[string]]::new()
    if($Baseline.name -cne 'Mode1_Profile1' -or -not $Baseline.activated -or $Baseline.pl1 -ne 80 -or $Baseline.pl2 -ne 80 -or $Baseline.pl4 -ne 165 -or $Baseline.amdSpl -gt $Baseline.amdSppt){$differences.Add('baseline:unsupported')}
    $expected=[Collections.Generic.Dictionary[string,string]]::new($Baseline.nodes,[StringComparer]::Ordinal)
    if($Phase -eq 'Applied'){
        $integerText=$ApplyPl1.ToString([Globalization.CultureInfo]::InvariantCulture);$coefficient=$integerText.TrimEnd('0')
        $expected['/CPU/PL1']='number:'+$coefficient+'e'+($integerText.Length-$coefficient.Length)
    }
    foreach($key in $expected.Keys){
        if(-not $Current.nodes.ContainsKey($key) -or -not [StringComparer]::Ordinal.Equals($expected[$key],$Current.nodes[$key])){$differences.Add($key)}
    }
    foreach($key in $Current.nodes.Keys){if(-not $expected.ContainsKey($key)){$differences.Add($key)}}
    if($Baseline.mainOptionSha256 -cne $Current.mainOptionSha256){$differences.Add('MainOption:sha256')}
    return [pscustomobject]@{matched=($differences.Count -eq 0);differences=$differences.ToArray();phase=$Phase}
}
