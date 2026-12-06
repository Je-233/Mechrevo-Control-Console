function Get-GcuSourceManifest {
    $serviceRoot = 'C:\Program Files\OEM\机械革命电竞控制台\UniwillService'
    $packageRoot = 'C:\Program Files\WindowsApps\ControlCenter3_3.17.42.0_x64__qg9e98r30y5x0'
    return [ordered]@{
        Bridge = [pscustomobject]@{Role='Bridge';Path="$serviceRoot\GCUBridge.exe";Hash='CF40A0F56D0AA48D7C4FE667A701C7FC212D323BC67376D63AFB003D5FB872DD';Version='1.0.1.10';ClientToken=0;Suffix=''}
        Service = [pscustomobject]@{Role='Service';Path="$serviceRoot\MyControlCenter\GCUService.exe";Hash='6D310D08F5BFE852C430A0562035591057950672BEFEFCB9FBF25CC8A8F18BCE';Version='1.0.2.70';ClientToken=0x7001C1E5;Suffix=''}
        Osd = [pscustomobject]@{Role='Osd';Path="$serviceRoot\MyControlCenter\OSDTpDetect.exe";Hash='E58DFC1C910926A8E5ED13E6766DA81390BE49CD8C9AA3AF9E348CCCE7F2F021';Version=$null;ClientToken=0x7000073C;Suffix=''}
        Tray = [pscustomobject]@{Role='Tray';Path="$packageRoot\Win32\SystrayComponent.exe";Hash='7866EFFF1AEA9BF97E6A7385BEFD26A911871121B46EFBF0451EC9FD473831F2';Version='1.0.0.19';ClientToken=0x70001D4B;Suffix='10'}
    }
}

function Get-GcuSessionGate {
    param($Snapshot, $Manifest)
    $gate = [ordered]@{Code='client_conflict';ClientRoles=@();EndpointKey=''}
    if ($Snapshot.OfficialUiOpen) { $gate.Code='official_ui_open'; return [pscustomobject]$gate }
    $rows = @($Snapshot.Connections | Where-Object { $_.State -notin @('TimeWait','Closed','DeleteTCB') })
    $listeners = @($rows | Where-Object { $_.State -eq 'Listen' -and $_.LocalPort -eq 13688 })
    if ($listeners.Count -eq 0) { $gate.Code='service_unavailable'; return [pscustomobject]$gate }
    $bridgeProcessId = $listeners[0].ProcessId
    foreach ($row in $listeners) {
        if (-not [StringComparer]::OrdinalIgnoreCase.Equals($row.Path,$Manifest.Bridge.Path) -or $row.ProcessId -ne $bridgeProcessId) {
            $gate.Code='source_mismatch'; return [pscustomobject]$gate
        }
    }
    if (-not ($listeners | Where-Object { $_.LocalAddress -in @('127.0.0.1','0.0.0.0') })) {
        $gate.Code='service_unavailable'; return [pscustomobject]$gate
    }
    $active = @($rows | Where-Object { $_.State -ne 'Listen' })
    if ($active | Where-Object { $_.State -ne 'Established' }) { return [pscustomobject]$gate }
    $clients = @($active | Where-Object { $_.RemotePort -eq 13688 })
    $servers = @($active | Where-Object { $_.LocalPort -eq 13688 })
    if ($clients.Count + $servers.Count -ne $active.Count -or $clients.Count -ne $servers.Count) { return [pscustomobject]$gate }
    $roles = [Collections.Generic.List[string]]::new()
    foreach ($client in $clients) {
        if ([IO.Path]::GetFileName($client.Path) -ieq 'GamingCenter3_Cross.exe') {
            $gate.Code='official_ui_open'; return [pscustomobject]$gate
        }
        if ($client.LocalAddress -notin @('127.0.0.1','::1','::ffff:127.0.0.1') -or $client.RemoteAddress -notin @('127.0.0.1','::1','::ffff:127.0.0.1')) {
            return [pscustomobject]$gate
        }
        $role = $null
        foreach ($candidate in @('Service','Osd','Tray')) {
            if ([StringComparer]::OrdinalIgnoreCase.Equals($client.Path,$Manifest[$candidate].Path)) { $role=$candidate; break }
        }
        if ($null -eq $role -or $roles.Contains($role)) { return [pscustomobject]$gate }
        $peer = @($servers | Where-Object {
            $_.LocalAddress -eq $client.RemoteAddress -and $_.RemoteAddress -eq $client.LocalAddress -and $_.RemotePort -eq $client.LocalPort
        })
        if ($peer.Count -ne 1 -or $peer[0].ProcessId -ne $bridgeProcessId -or -not [StringComparer]::OrdinalIgnoreCase.Equals($peer[0].Path,$Manifest.Bridge.Path)) {
            return [pscustomobject]$gate
        }
        $roles.Add($role)
    }
    if (-not $roles.Contains('Service')) { $gate.Code='service_unavailable'; return [pscustomobject]$gate }
    $endpoints = [string[]]@($rows | ForEach-Object {
        '{0}|{1}|{2}|{3}|{4}|{5}|{6}' -f $_.State,$_.LocalAddress,$_.LocalPort,$_.RemoteAddress,$_.RemotePort,$_.ProcessId,$_.Path.ToUpperInvariant()
    })
    [Array]::Sort($endpoints,[StringComparer]::Ordinal)
    $gate.Code='ok'; $gate.ClientRoles=$roles.ToArray(); $gate.EndpointKey=$endpoints -join "`n"
    return [pscustomobject]$gate
}

function Select-GcuIdentity {
    param([string[]]$RegisteredIds, [string[]]$ActiveIds, [string]$ServiceId)
    $occupied = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    [void]$occupied.Add($ServiceId)
    foreach ($id in $ActiveIds) { [void]$occupied.Add($id) }
    for ($index=0; $index -lt $RegisteredIds.Count; $index++) {
        if (-not [string]::IsNullOrEmpty($RegisteredIds[$index]) -and -not $occupied.Contains($RegisteredIds[$index])) { return $index }
    }
    return -1
}

function New-GcuNativeBoundary {
    return @{
IsAdministrator={
            $identity=[Security.Principal.WindowsIdentity]::GetCurrent()
            try { ([Security.Principal.WindowsPrincipal]::new($identity)).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator) }
            finally { $identity.Dispose() }
        }
ReadSource={ param($spec)
            $bytes=[IO.File]::ReadAllBytes($spec.Path)
            [pscustomobject]@{Role=$spec.Role;Path=$spec.Path;Bytes=$bytes;Hash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes));Version=[Diagnostics.FileVersionInfo]::GetVersionInfo($spec.Path).FileVersion}
        }
ReadSession={
            $connections=@(Get-NetTCPConnection -ErrorAction Stop | Where-Object {
                ($_.LocalPort -eq 13688 -or $_.RemotePort -eq 13688) -and $_.State -notin @('TimeWait','Closed','DeleteTCB')
            })
            $paths=@{}
            foreach ($owner in @($connections.OwningProcess | Select-Object -Unique)) {
                $process=Get-CimInstance -ClassName Win32_Process -Filter "ProcessId = $owner" -Property ExecutablePath -ErrorAction Stop
                $paths[$owner]=$process.ExecutablePath
            }
            $main=@(Get-CimInstance -ClassName Win32_Process -Filter "Name = 'GamingCenter3_Cross.exe'" -Property ProcessId -ErrorAction Stop)
            $rows=@($connections | ForEach-Object {
                [pscustomobject]@{State=[string]$_.State;LocalAddress=$_.LocalAddress;LocalPort=[int]$_.LocalPort;RemoteAddress=$_.RemoteAddress;RemotePort=[int]$_.RemotePort;ProcessId=[int]$_.OwningProcess;Path=$paths[$_.OwningProcess]}
            })
            [pscustomobject]@{OfficialUiOpen=($main.Count -gt 0);Connections=$rows}
        }
ReadRegistry={
            $base=[Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::LocalMachine,[Microsoft.Win32.RegistryView]::Registry64)
            try {
                $key=$base.OpenSubKey('SOFTWARE\OEM\GamingCenter2',$false)
                if ($null -eq $key) { throw 'branch_mismatch' }
                try { @{View='Registry64';CustomizeTarget=$key.GetValue('CustomizeTarget',$null);AppType=$key.GetValue('AppType',$null)} }
                finally { $key.Dispose() }
            } finally { $base.Dispose() }
        }
ReadLiteral={ param($image,$token)
            $stream=[IO.MemoryStream]::new($image.Bytes,$false)
            $pe=$null
            try {
                $pe=[Reflection.PortableExecutable.PEReader]::new($stream)
                $metadata=[Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
                $metadata.GetUserString([Reflection.Metadata.Ecma335.MetadataTokens]::UserStringHandle($token -band 0x00FFFFFF))
            } finally {
                if ($null -ne $pe) { $pe.Dispose() }
                $stream.Dispose()
            }
        }
    }
}