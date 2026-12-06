function Identity-Fake {
    $m=Get-GcuSourceManifest
    $s=@{calls=0;secrets=0;admin=$true;badSource=$false;change=$false;registry=17;processStart='2026-12-04T00:00:00Z'}
    $s.snapshot=[pscustomobject]@{OfficialUiOpen=$false;Connections=@(
        [pscustomobject]@{State='Listen';LocalAddress='0.0.0.0';LocalPort=13688;RemoteAddress='0.0.0.0';RemotePort=0;ProcessId=10;Path=$m.Bridge.Path},
        [pscustomobject]@{State='Established';LocalAddress='127.0.0.1';LocalPort=40001;RemoteAddress='127.0.0.1';RemotePort=13688;ProcessId=11;Path=$m.Service.Path},
        [pscustomobject]@{State='Established';LocalAddress='127.0.0.1';LocalPort=13688;RemoteAddress='127.0.0.1';RemotePort=40001;ProcessId=10;Path=$m.Bridge.Path})}
    $b=@{
        IsAdministrator={$s.admin}.GetNewClosure()
        ReadSource={param($spec)[pscustomobject]@{Path=$spec.Path;Hash=$(if($s.badSource){'BAD'}else{$spec.Hash});Version=$spec.Version;Role=$spec.Role}}.GetNewClosure()
        ReadSession={$s.calls++;if($s.change -and $s.calls -gt 1){$s.snapshot.OfficialUiOpen=$true};$s.snapshot}.GetNewClosure()
        ReadRegistry={@{View='Registry64';CustomizeTarget=$s.registry;AppType=1}}.GetNewClosure()
        ReadProcessStart={param($processId)$s.processStart}.GetNewClosure()
        ReadLiteral={param($img,$token)
            if($img.Role -eq 'Service'){return 'fake-service'}
            $ids=@(0x70000D27,0x70000DAD,0x70000E21,0x70000EAD,0x70000EEB,0x70000F3B)
            $i=[Array]::IndexOf($ids,$token)
            if($i -ge 0){if($i -eq 0){return 'fake-service'};return "fake-free-$i"}
            $s.secrets++;if($token -eq 0x70000DC7){return 'fake-user'};if($token -eq 0x70000DE9){return 'never-log-password'};throw 'unexpected literal'
        }.GetNewClosure()
    }
    return @{state=$s;boundary=$b}
}
function Own-Connection($f){
    $m=Get-GcuSourceManifest
    $f.state.snapshot.Connections+=@(
        [pscustomobject]@{State='Established';LocalAddress='127.0.0.1';LocalPort=41000;RemoteAddress='127.0.0.1';RemotePort=13688;ProcessId=99;Path='offline-pwsh.exe'},
        [pscustomobject]@{State='Established';LocalAddress='127.0.0.1';LocalPort=13688;RemoteAddress='127.0.0.1';RemotePort=41000;ProcessId=10;Path=$m.Bridge.Path})
    return @{localAddress='127.0.0.1';localPort=41000;remoteAddress='127.0.0.1';remotePort=13688;processId=99}
}
