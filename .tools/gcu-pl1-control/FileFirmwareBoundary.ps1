#Requires -Version 7.5
function Get-GcuFirmwareSourceManifest {
    $directory='D:\Tools\Codex\Codex Project\Control Panel-Enhanced​​\Performance Measurement-Module​​\.build\rr\bin\PerformanceTuner.App\Release\net10.0-windows10.0.19041.0\win-x64'
    # 固定摘要来自既有 release-artifacts.json；准备包摘要不能替代此可信版本约束。
    foreach($item in @(
        @('PerformanceTuner.Core','9E284D416695F87A659578CDEB7C7D9055CD73F0598BC62390B30B9C86C8EB6B','64fed4a7-7900-40b3-ad89-0cdb5afa89af'),
        @('CpuCalibration','AE24DD478FDF07806DFC9A553E061784C21E214402EEF96EDB64532CD9512CEF','5278c1c7-e841-4d84-846d-0d33f755ca3d'),
        @('GpuCalibration','A7C22E2C4EE4594AD648785F4332F863631674208C48A77180AB72A6C7A22D68','c856bde3-66e4-4eed-ad53-9bd08d333487'),
        @('PerformanceTuner.CpuControl.Windows','F490B11AFFF299068547D48B1CE809CC5DC3FD7BA009C792B4EF03A5F8736688','cace6d1d-9c32-4f75-9d56-8a066d8a3202')
    )){
        [pscustomobject]@{Name=$item[0];Path=[IO.Path]::Combine($directory,$item[0]+'.dll');Sha256=$item[1];Mvid=$item[2]}
    }
}

function Get-GcuFirmwarePackageFiles {
    Get-GcuFirmwareSourceManifest | ForEach-Object Path
}

function Read-GcuBoundaryFileBytes {
    param([Parameter(Mandatory)][string]$Path,
        [scriptblock]$ReadAttributes={param($path)[IO.File]::GetAttributes($path)},
        [scriptblock]$ReadFile={param($path)return ,([IO.File]::ReadAllBytes($path))})
    $ErrorActionPreference='Stop'
    $allowed=@(
        'C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\UserPofiles\Mode1_Profile1.json',
        'C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\UserPofiles\MainOption.json'
    )+@(Get-GcuFirmwarePackageFiles)
    if($Path -cnotin $allowed){throw 'File path is outside the fixed boundary.'}
    $components=[Collections.Generic.List[string]]::new()
    for($current=$Path;$null -ne $current;$current=[IO.Path]::GetDirectoryName($current)){$components.Add($current)}
    for($index=$components.Count-1;$index -ge 0;$index--){
        $attributes=& $ReadAttributes $components[$index]
        if($null -eq $attributes -or ($attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'File path contains a link or unavailable component.'}
    }
    $bytes=& $ReadFile $Path
    if($bytes -isnot [byte[]]){throw 'File boundary must return original bytes.'}
    return ,$bytes
}

function Invoke-GcuFirmwareRead {
    param([hashtable]$Native)
    $ErrorActionPreference='Stop'
    try {
        if($null -eq $Native){
            if(-not $IsWindows -or [Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture -ne 'X64' -or [Environment]::Version.Major -ne 10){throw 'Unsupported firmware host.'}
            $Native=@{
                ReadBytes={param($path)Read-GcuBoundaryFileBytes -Path $path}
                LoadedAssemblies={[AppDomain]::CurrentDomain.GetAssemblies()}
                LoadAssembly={param($path)[Reflection.Assembly]::LoadFrom($path)}
                InvokeRead={param($assembly)
                    $type=$assembly.GetType('PerformanceTuner.CpuControl.Windows.GamePlFirmware',$true)
                    $method=$type.GetMethod('Read',[Type[]]@())
                    if($null -eq $method -or -not $method.IsStatic){throw 'Expected firmware method unavailable.'}
                    $method.Invoke($null,@())
                }
            }
        }
        foreach($name in @('ReadBytes','LoadedAssemblies','LoadAssembly','InvokeRead')){
            if($Native[$name] -isnot [scriptblock]){throw 'Missing firmware callback.'}
        }
        $manifest=@(Get-GcuFirmwareSourceManifest)
        foreach($spec in $manifest){
            $bytes=& $Native.ReadBytes $spec.Path
            if($bytes -isnot [byte[]] -or [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)) -cne $spec.Sha256){throw 'Firmware assembly changed.'}
        }
        $loaded=@(& $Native.LoadedAssemblies)
        foreach($spec in $manifest){
            $sameName=@($loaded|Where-Object {$_.GetName().Name -ceq $spec.Name})
            if($sameName.Count -gt 1){throw 'Multiple firmware assemblies loaded.'}
            if($sameName.Count -eq 1 -and (-not [StringComparer]::OrdinalIgnoreCase.Equals($sameName[0].Location,$spec.Path) -or $sameName[0].ManifestModule.ModuleVersionId -ne [Guid]$spec.Mvid)){throw 'Another firmware assembly is already loaded.'}
        }
        $hostAssembly=$null
        foreach($spec in $manifest){
            $assembly=& $Native.LoadAssembly $spec.Path
            if($null -eq $assembly -or $assembly.GetName().Name -cne $spec.Name -or -not [StringComparer]::OrdinalIgnoreCase.Equals($assembly.Location,$spec.Path) -or $assembly.ManifestModule.ModuleVersionId -ne [Guid]$spec.Mvid){throw 'Loaded firmware assembly identity changed.'}
            if($spec.Name -ceq 'PerformanceTuner.CpuControl.Windows'){$hostAssembly=$assembly}
        }
        # GamePlFirmware.Read 自身完成一次读取和 finally 关闭；仅正常返回后才确认 closed。
        $value=& $Native.InvokeRead $hostAssembly
        if($null -eq $value){throw 'Firmware value unavailable.'}
        return [pscustomobject]@{values=@($value.Pl1,$value.Pl2,$value.Pl4);closed=$true}
    } catch {throw 'Firmware read or close failed.'}
}

function New-GcuFileFirmwareBoundary {
    param([scriptblock]$ReadBytes,[scriptblock]$ReadFirmware)
    if($PSBoundParameters.Count -eq 0){
        $ReadBytes={param($path)Read-GcuBoundaryFileBytes -Path $path}
        $ReadFirmware={Invoke-GcuFirmwareRead}
    } elseif($null -eq $ReadBytes -or $null -eq $ReadFirmware){throw 'Inject both file and firmware callbacks.'}
    $parserPath=[IO.Path]::Combine($PSScriptRoot,'ProfileSnapshot.ps1')
    return @{
        ReadSnapshot={
            $ErrorActionPreference='Stop'
            try {
                $profile=& $ReadBytes 'C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\UserPofiles\Mode1_Profile1.json'
                $main=& $ReadBytes 'C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\UserPofiles\MainOption.json'
                if($profile -isnot [byte[]] -or $main -isnot [byte[]]){throw 'Expected original file bytes.'}
                . $parserPath
                $snapshot=ConvertFrom-GcuProfileBytes -ProfileBytes $profile -MainOptionBytes $main
                return $snapshot
            } catch {throw 'Fixed profile snapshot unavailable.'}
        }.GetNewClosure()
        ReadFirmware={
            $ErrorActionPreference='Stop'
            try {
                $reply=& $ReadFirmware
                if($null -eq $reply -or $reply.closed -isnot [bool] -or -not $reply.closed){throw 'Firmware close unconfirmed.'}
                $values=@($reply.values)
                if($values.Count -ne 3){throw 'Firmware values unavailable.'}
                foreach($value in $values){if(($value -isnot [int] -and $value -isnot [long]) -or $value -lt 0 -or $value -gt 255){throw 'Invalid firmware value.'}}
                return [pscustomobject]@{values=$values.Clone();closed=$true}
            } catch {throw 'Firmware read or close failed.'}
        }.GetNewClosure()
    }
}
