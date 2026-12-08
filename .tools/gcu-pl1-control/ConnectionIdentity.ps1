#Requires -Version 7.5
. (Join-Path $PSScriptRoot '../gcu-readonly-state/Preflight.ReadOnly.ps1')
. (Join-Path $PSScriptRoot '../gcu-readonly-state/OffsetProbe.ps1')

function Get-GcuConnectionStamp($Boundary,$Manifest,$Snapshot){
    $gate=Get-GcuSessionGate $Snapshot $Manifest
    if($gate.Code -cne 'ok'){throw 'Session identity unavailable.'}
    $instances=@(foreach($id in @($Snapshot.Connections | Where-Object State -notin @('TimeWait','Closed','DeleteTCB') | Select-Object -ExpandProperty ProcessId -Unique | Sort-Object)){
        $start=& $Boundary.ReadProcessStart $id
        if([string]::IsNullOrWhiteSpace([string]$start)){throw 'Process instance unavailable.'}
        '{0}|{1}' -f $id,$start
    })
    $bytes=[Text.Encoding]::UTF8.GetBytes($gate.EndpointKey+"`n"+($instances -join "`n"))
    return [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
}

function New-GcuConnectionContext {
    param([Parameter(Mandatory)][hashtable]$Boundary)
    $identityState=@{identity=$null;credentials=$null;bridgeProcessId=0;preflightCode=$null}
    $identityManifest=Get-GcuSourceManifest
    $identityBoundary=$Boundary
    $wrapped=$Boundary.Clone()
    $wrapped.ReadSession={
        $snapshot=& $identityBoundary.ReadSession
        $gate=Get-GcuSessionGate $snapshot $identityManifest
        if($gate.Code -cne 'ok'){$identityState.preflightCode=[string]$gate.Code;return $snapshot}
        try{$stamp=Get-GcuConnectionStamp $identityBoundary $identityManifest $snapshot}
        catch{$identityState.preflightCode='process_instance_unavailable';throw 'Process instance unavailable.'}
        if($null -ne $identityState.identity -and $identityState.identity -cne $stamp){$identityState.preflightCode='process_instance_changed';throw 'Process instance changed.'}
        $identityState.identity=$stamp
        $identityState.bridgeProcessId=@($snapshot.Connections|Where-Object { $_.State -eq 'Listen' -and $_.LocalPort -eq 13688 })[0].ProcessId
        return $snapshot
    }
    # 复用原预检和身份选择；此回调仅接收内存凭据，不执行查询。
    $wrapped.QueryStatus={param($id,$user,$password)
        $identityState.credentials=@{clientId=$id;username=$user;password=$password}
        return @{Authenticated=$false;QueryHandshakeCompleted=$false}
    }
    $reply=Invoke-GcuOffsetProbeCore -Boundary $wrapped -CpuPl
    if($null -eq $identityState.credentials){
        $preflightCode=if($null -ne $identityState.preflightCode){$identityState.preflightCode}else{[string]$reply.code}
        if($preflightCode -cnotin @('requires_admin','source_mismatch','service_unavailable','official_ui_open','client_conflict','branch_mismatch',
            'process_instance_unavailable','process_instance_changed','query_failed','query_unconfirmed','unexpected_error')){$preflightCode='unexpected_error'}
        $ex=[Management.Automation.RuntimeException]::new('Connection preflight rejected: '+$preflightCode)
        $ex.Data['GcuPreflightCode']=$preflightCode
        throw $ex
    }
    return [pscustomobject]@{
        boundary=$Boundary;manifest=$identityManifest;identity=$identityState.identity;bridgeProcessId=$identityState.bridgeProcessId;rejected=$false
        clientId=$identityState.credentials.clientId;username=$identityState.credentials.username;password=$identityState.credentials.password
    }
}

function Read-GcuConnectionIdentity {
    param([Parameter(Mandatory)]$Context,[AllowNull()][hashtable]$OwnEndpoint)
    if($Context.rejected){throw 'Previously observed identity conflict.'}
    try {
        foreach($spec in $Context.manifest.Values){
            $image=& $Context.boundary.ReadSource $spec
            if(-not [StringComparer]::OrdinalIgnoreCase.Equals($image.Path,$spec.Path) -or $image.Hash -cne $spec.Hash -or ($null -ne $spec.Version -and $image.Version -cne $spec.Version)){throw 'Source changed.'}
        }
        $registry=& $Context.boundary.ReadRegistry
        if($registry.View -cne 'Registry64' -or $registry.CustomizeTarget -ne 17 -or $registry.AppType -ne 1){throw 'Branch changed.'}
        $snapshot=& $Context.boundary.ReadSession
        if($null -ne $OwnEndpoint){
            if($OwnEndpoint.localAddress -cne '127.0.0.1' -or $OwnEndpoint.remoteAddress -cne '127.0.0.1' -or $OwnEndpoint.remotePort -ne 13688 -or $OwnEndpoint.localPort -lt 1 -or $OwnEndpoint.processId -lt 1){throw 'Own endpoint invalid.'}
            $clients=@($snapshot.Connections|Where-Object { $_.State -eq 'Established' -and $_.LocalAddress -ceq $OwnEndpoint.localAddress -and $_.LocalPort -eq $OwnEndpoint.localPort -and $_.RemoteAddress -ceq $OwnEndpoint.remoteAddress -and $_.RemotePort -eq $OwnEndpoint.remotePort -and $_.ProcessId -eq $OwnEndpoint.processId })
            $peers=@($snapshot.Connections|Where-Object { $_.State -eq 'Established' -and $_.LocalAddress -ceq $OwnEndpoint.remoteAddress -and $_.LocalPort -eq $OwnEndpoint.remotePort -and $_.RemoteAddress -ceq $OwnEndpoint.localAddress -and $_.RemotePort -eq $OwnEndpoint.localPort -and $_.ProcessId -eq $Context.bridgeProcessId -and [StringComparer]::OrdinalIgnoreCase.Equals($_.Path,$Context.manifest.Bridge.Path) })
            if($clients.Count -ne 1 -or $peers.Count -ne 1){throw 'Own connection pair unconfirmed.'}
            $snapshot=[pscustomobject]@{OfficialUiOpen=$snapshot.OfficialUiOpen;Connections=@($snapshot.Connections|Where-Object {-not [object]::ReferenceEquals($_,$clients[0]) -and -not [object]::ReferenceEquals($_,$peers[0])})}
        }
        $stamp=Get-GcuConnectionStamp $Context.boundary $Context.manifest $snapshot
        if($stamp -cne $Context.identity){throw 'Session identity changed.'}
        return $stamp
    } catch {$Context.rejected=$true;throw 'Connection identity unconfirmed.'}
}

function New-GcuConnectionNativeBoundary {
    $boundary=New-GcuNativeBoundary
    $boundary.ReadProcessStart={param($processId)
        $process=Get-CimInstance -ClassName Win32_Process -Filter "ProcessId = $processId" -Property CreationDate -ErrorAction Stop
        if($null -eq $process.CreationDate){throw 'Process instance unavailable.'}
        $process.CreationDate.ToUniversalTime().ToString('O')
    }
    return $boundary
}
