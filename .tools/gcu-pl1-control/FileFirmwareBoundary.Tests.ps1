#Requires -Version 7.5
. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot 'ProfileSnapshot.ps1')
$implementation=Join-Path $PSScriptRoot 'FileFirmwareBoundary.ps1'
if([IO.File]::Exists($implementation)){. $implementation}
$profilePath='C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\UserPofiles\Mode1_Profile1.json'
$mainOptionPath='C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\UserPofiles\MainOption.json'

Check 'boundary definition and default creation do not call native IO' {
    Assert ($null -ne (Get-Command New-GcuFileFirmwareBoundary -ErrorAction SilentlyContinue))
    $before=@([AppDomain]::CurrentDomain.GetAssemblies()|ForEach-Object FullName)
    . $implementation
    function Read-GcuBoundaryFileBytes {throw 'Unexpected native file read'}
    function Invoke-GcuFirmwareRead {throw 'Unexpected firmware read'}
    $boundary=New-GcuFileFirmwareBoundary
    Assert ($boundary -is [hashtable]);Assert ($boundary.Keys.Count -eq 2)
    Assert ($boundary.ReadSnapshot -is [scriptblock]);Assert ($boundary.ReadFirmware -is [scriptblock])
    $after=@([AppDomain]::CurrentDomain.GetAssemblies()|Where-Object {$_.FullName -notin $before -and $_.GetName().Name -in @('PerformanceTuner.Core','CpuCalibration','GpuCalibration','PerformanceTuner.CpuControl.Windows')})
    Assert ($after.Count -eq 0)
}
Check 'injected callbacks remain deferred until their corresponding operation' {
    $state=@{files=0;firmware=0}
    $boundary=New-GcuFileFirmwareBoundary -ReadBytes {$state.files++;return ,(Bytes (Profile))}.GetNewClosure() -ReadFirmware {$state.firmware++;@{values=@(80,80,165);closed=$true}}.GetNewClosure()
    Assert ($state.files -eq 0 -and $state.firmware -eq 0)
    $result=& $boundary.ReadFirmware
    Assert ($state.files -eq 0 -and $state.firmware -eq 1)
    Assert ($result.closed -ceq $true -and ($result.values -join ',') -ceq '80,80,165')
}
Check 'snapshot reads only the two fixed paths and preserves original binary bytes' {
    $calls=[Collections.Generic.List[string]]::new()
    $profile=Bytes (([char]0xFEFF)+"`r`n"+(Profile)+"`r`n")
    $main=[byte[]]@(0,255,0,10)
    $read={param($path)$calls.Add($path);if($path -ceq $profilePath){return ,$profile};if($path -ceq $mainOptionPath){return ,$main};throw 'Unexpected path'}.GetNewClosure()
    $boundary=New-GcuFileFirmwareBoundary -ReadBytes $read -ReadFirmware {throw 'Unexpected firmware read'}
    $snapshot=& $boundary.ReadSnapshot
    Assert (($calls -join '|') -ceq ($profilePath+'|'+$mainOptionPath))
    Assert ([Convert]::ToBase64String($snapshot.profileBytes) -ceq [Convert]::ToBase64String($profile))
    Assert ([Convert]::ToBase64String($snapshot.mainOptionBytes) -ceq 'AP8ACg==')
    Assert ($snapshot.profileSha256 -ceq [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($profile)))
    $profile[0]=0;$main[0]=1
    Assert ($snapshot.profileBytes[0] -eq 239 -and $snapshot.mainOptionBytes[0] -eq 0)
}
Check 'changed Name remains observable without redirecting either fixed path' {
    foreach($name in @('Mode1_Profile2','..\elsewhere','mode1_profile1','C:\elsewhere')){
        $calls=[Collections.Generic.List[string]]::new()
        $profile=Bytes ((Profile).Replace('Mode1_Profile1',$name.Replace('\','\\')))
        $read={param($path)$calls.Add($path);if($path -ceq $profilePath){return ,$profile};return ,([byte[]]@(0))}.GetNewClosure()
        $boundary=New-GcuFileFirmwareBoundary -ReadBytes $read -ReadFirmware {throw 'Unexpected firmware read'}
        $snapshot=& $boundary.ReadSnapshot
        Assert ($snapshot.name -ceq $name)
        Assert ([Convert]::ToBase64String($snapshot.profileBytes) -ceq [Convert]::ToBase64String($profile))
        Assert (($calls -join '|') -ceq ($profilePath+'|'+$mainOptionPath))
    }
}
Check 'profile parse failures and nonbyte callback results are rejected' {
    foreach($bad in @('{',(Profile).Replace('"PL1":80','"PL1":80,"PL1":75'),(Profile).Replace('"PL1":80','"PL1":"80"'))){
        $read={param($path)if($path -ceq $profilePath){return ,(Bytes $bad)};return ,([byte[]]@(0))}.GetNewClosure()
        $boundary=New-GcuFileFirmwareBoundary -ReadBytes $read -ReadFirmware {throw 'Unexpected firmware read'}
        Assert-Rejected {& $boundary.ReadSnapshot}
    }
    foreach($bad in @($null,'{"Name":"Mode1_Profile1"}',[object[]]@(1,2,3))){
        $read={return ,$bad}.GetNewClosure()
        $boundary=New-GcuFileFirmwareBoundary -ReadBytes $read -ReadFirmware {throw 'Unexpected firmware read'}
        Assert-Rejected {& $boundary.ReadSnapshot}
    }
}
Check 'missing MainOption or file errors never produce a partial successful snapshot' {
    foreach($failurePath in @($profilePath,$mainOptionPath)){
        $read={param($path)if($path -ceq $failurePath){throw 'sensitive-path-detail'};return ,(Bytes (Profile))}.GetNewClosure()
        $boundary=New-GcuFileFirmwareBoundary -ReadBytes $read -ReadFirmware {throw 'Unexpected firmware read'}
        $outputs=[Collections.Generic.List[object]]::new();$message=''
        try{& $boundary.ReadSnapshot|ForEach-Object {$outputs.Add($_)}}catch{$message=$_.Exception.Message}
        Assert ($outputs.Count -eq 0 -and $message.Length -gt 0 -and $message -notmatch 'sensitive-path-detail')
    }
}
Check 'firmware callback executes once per request without caching old values' {
    $state=@{calls=0}
    $read={$state.calls++;@{values=@((80-5*$state.calls),80,165);closed=$true}}.GetNewClosure()
    $boundary=New-GcuFileFirmwareBoundary -ReadBytes {throw 'Unexpected file read'} -ReadFirmware $read
    $first=& $boundary.ReadFirmware;$second=& $boundary.ReadFirmware
    Assert ($state.calls -eq 2 -and $first.values[0] -eq 75 -and $second.values[0] -eq 70)
}
Check 'firmware close failure wrong types and exceptions do not report success or leak details' {
    foreach($reply in @(@{values=@(80,80,165);closed=$false},@{values=@(80,80,165);closed='true'},@{values=@(80,80,165)},@{values=@('80',80,165);closed=$true},@{values=@(80,80);closed=$true},@{values=@(80,80,256);closed=$true},$null)){
        $callback={return $reply}.GetNewClosure()
        $boundary=New-GcuFileFirmwareBoundary -ReadBytes {throw 'Unexpected file read'} -ReadFirmware $callback
        Assert-Rejected {& $boundary.ReadFirmware}
    }
    $state=@{calls=0};$outputs=[Collections.Generic.List[object]]::new();$message=''
    $boundary=New-GcuFileFirmwareBoundary -ReadBytes {throw 'Unexpected file read'} -ReadFirmware {$state.calls++;throw 'sensitive-firmware-error'}.GetNewClosure()
    try{& $boundary.ReadFirmware|ForEach-Object {$outputs.Add($_)}}catch{$message=$_.Exception.Message}
    Assert ($outputs.Count -eq 0 -and $state.calls -eq 1 -and $message.Length -gt 0 -and $message -notmatch 'sensitive-firmware-error')
}
Check 'partial injection is rejected without creating a mixed native boundary' {
    Assert ($null -ne (Get-Command New-GcuFileFirmwareBoundary -ErrorAction SilentlyContinue))
    Assert-Rejected {New-GcuFileFirmwareBoundary -ReadBytes {throw 'must not run'}}
    Assert-Rejected {New-GcuFileFirmwareBoundary -ReadFirmware {throw 'must not run'}}
}
Check 'default callbacks retain private module command visibility after factory returns' {
    $profile=Bytes (Profile)
    $module=New-Module -ArgumentList $implementation,$profile -ScriptBlock {
        param($source,$bytes)
        . $source
        $script:fixture=$bytes
        $script:fileCalls=[Collections.Generic.List[string]]::new();$script:firmwareCalls=0
        function Read-GcuBoundaryFileBytes {
            param($Path)
            $script:fileCalls.Add($Path)
            if($Path.EndsWith('\Mode1_Profile1.json')){return ,$script:fixture}
            return ,([byte[]]@(1,2,3))
        }
        function Invoke-GcuFirmwareRead {$script:firmwareCalls++;return @{values=@(75,80,165);closed=$true}}
        Export-ModuleMember -Function New-GcuFileFirmwareBoundary
    }
    $boundary=& $module {New-GcuFileFirmwareBoundary}
    Assert ((& $module {$script:fileCalls.Count}) -eq 0)
    Assert ((& $module {$script:firmwareCalls}) -eq 0)
    $snapshot=& $boundary.ReadSnapshot;$firmware=& $boundary.ReadFirmware
    Assert ($snapshot.name -ceq 'Mode1_Profile1' -and $firmware.closed -ceq $true)
    Assert ((& $module {$script:fileCalls -join '|'}) -ceq ($profilePath+'|'+$mainOptionPath))
    Assert ((& $module {$script:firmwareCalls}) -eq 1)
}
Check 'fixed file reader rejects nonallowlisted paths before any IO' {
    Assert ($null -ne (Get-Command Read-GcuBoundaryFileBytes -ErrorAction SilentlyContinue))
    foreach($path in @('C:\other.json',($profilePath+'\..\Mode1_Profile2.json'),($profilePath+':stream'))){
        $state=@{calls=0}
        Assert-Rejected {Read-GcuBoundaryFileBytes -Path $path -ReadAttributes {$state.calls++;[IO.FileAttributes]::Normal}.GetNewClosure() -ReadFile {$state.calls++;return ,([byte[]]@(0))}.GetNewClosure()}
        Assert ($state.calls -eq 0)
    }
}
Check 'fixed file reader rejects links in each observed path component before content read' {
    Assert ($null -ne (Get-Command Read-GcuBoundaryFileBytes -ErrorAction SilentlyContinue))
    foreach($linkPath in @('C:\','C:\Program Files','C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\UserPofiles',$profilePath)){
        $state=@{reads=0}
        $attributes={param($path)if($path -ceq $linkPath){return [IO.FileAttributes]::ReparsePoint};return [IO.FileAttributes]::Normal}.GetNewClosure()
        Assert-Rejected {Read-GcuBoundaryFileBytes -Path $profilePath -ReadAttributes $attributes -ReadFile {$state.reads++;return ,([byte[]]@(0))}.GetNewClosure()}
        Assert ($state.reads -eq 0)
    }
}
Check 'fixed file reader performs one content read and retains zero length MainOption' {
    $state=@{reads=0};$seen=[Collections.Generic.List[string]]::new()
    $bytes=Read-GcuBoundaryFileBytes -Path $mainOptionPath -ReadAttributes {param($path)$seen.Add($path);[IO.FileAttributes]::Normal}.GetNewClosure() -ReadFile {param($path)$state.reads++;Assert ($path -ceq $mainOptionPath);return ,([byte[]]@())}.GetNewClosure()
    Assert ($state.reads -eq 1 -and $bytes -is [byte[]] -and $bytes.Length -eq 0)
    Assert ($seen[0] -ceq 'C:\' -and $seen[-1] -ceq $mainOptionPath)
}

function New-TestFirmwareNative {
    $state=@{reads=0;loads=0;invokes=0;tamper=$false;throwRead=$false;loaded=@();loadWrong=$false}
    $manifest=@(Get-GcuFirmwareSourceManifest)
    $native=@{
        ReadBytes={param($path)$state.reads++;$bytes=[IO.File]::ReadAllBytes($path);if($state.tamper){$bytes[0]=$bytes[0] -bxor 1};return ,$bytes}.GetNewClosure()
        LoadedAssemblies={return $state.loaded}.GetNewClosure()
        LoadAssembly={param($path)
            $state.loads++;$spec=@($manifest|Where-Object Path -CEQ $path)[0]
            $assembly=[pscustomobject]@{Location=$path;ManifestModule=@{ModuleVersionId=if($state.loadWrong){[Guid]::Empty}else{[Guid]$spec.Mvid}};TestName=$spec.Name}
            $assembly|Add-Member -MemberType ScriptMethod -Name GetName -Value {return @{Name=$this.TestName}}
            return $assembly
        }.GetNewClosure()
        InvokeRead={param($assembly)$state.invokes++;if($state.throwRead){throw 'synthetic read or close failure'};[pscustomobject]@{Pl1=75;Pl2=80;Pl4=165}}.GetNewClosure()
    }
    return @{state=$state;native=$native;manifest=$manifest}
}
Check 'firmware package lists all four pinned project assemblies without loading them' {
    $files=@(Get-GcuFirmwarePackageFiles);$manifest=@(Get-GcuFirmwareSourceManifest)
    $root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
    $names=@('PerformanceTuner.Core.dll','CpuCalibration.dll','GpuCalibration.dll','PerformanceTuner.CpuControl.Windows.dll')
    Assert ($files.Count -eq 4 -and $manifest.Count -eq 4)
    for($i=0;$i -lt 4;$i++){
        Assert ($files[$i] -ceq [IO.Path]::Combine($root,'.build/rr/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64',$names[$i]).Replace('/','\'))
        Assert ($manifest[$i].Path -ceq $files[$i])
        Assert ((Get-FileHash -LiteralPath $files[$i] -Algorithm SHA256).Hash -ceq $manifest[$i].Sha256)
    }
}
Check 'native firmware verifies fixed files before loading and invokes existing reader once' {
    $test=New-TestFirmwareNative
    $result=Invoke-GcuFirmwareRead -Native $test.native
    Assert ($test.state.reads -eq 4 -and $test.state.loads -eq 4 -and $test.state.invokes -eq 1)
    Assert ($result.closed -ceq $true -and ($result.values -join ',') -ceq '75,80,165')
}
Check 'tampered pinned file cannot reach assembly load or firmware method' {
    $test=New-TestFirmwareNative;$test.state.tamper=$true
    Assert-Rejected {Invoke-GcuFirmwareRead -Native $test.native}
    Assert ($test.state.loads -eq 0 -and $test.state.invokes -eq 0)
}
Check 'wrong loaded assembly or reused old build is rejected before firmware method' {
    $test=New-TestFirmwareNative;$test.state.loadWrong=$true
    Assert-Rejected {Invoke-GcuFirmwareRead -Native $test.native}
    Assert ($test.state.invokes -eq 0)
    $test=New-TestFirmwareNative
    $old=[pscustomobject]@{Location='D:\old\PerformanceTuner.Core.dll';ManifestModule=@{ModuleVersionId=[Guid]$test.manifest[0].Mvid};TestName='PerformanceTuner.Core'}
    $old|Add-Member -MemberType ScriptMethod -Name GetName -Value {return @{Name=$this.TestName}}
    $test.state.loaded=@($old)
    Assert-Rejected {Invoke-GcuFirmwareRead -Native $test.native}
    Assert ($test.state.invokes -eq 0)
}
Check 'existing reader throwing during close cannot return closed true' {
    $test=New-TestFirmwareNative;$test.state.throwRead=$true
    $outputs=[Collections.Generic.List[object]]::new();$caught=$false
    try{Invoke-GcuFirmwareRead -Native $test.native|ForEach-Object {$outputs.Add($_)}}catch{$caught=$true}
    Assert ($caught -and $outputs.Count -eq 0 -and $test.state.invokes -eq 1)
}
Finish-Tests
