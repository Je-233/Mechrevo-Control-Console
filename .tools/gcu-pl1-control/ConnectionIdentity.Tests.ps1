. (Join-Path $PSScriptRoot 'TestSupport.ps1')
. (Join-Path $PSScriptRoot '../gcu-readonly-state/Preflight.ReadOnly.ps1')
$source=Join-Path $PSScriptRoot 'ConnectionIdentity.ps1'
if(Test-Path $source){. $source}
. (Join-Path $PSScriptRoot 'IdentityTestSupport.ps1')
Check 'fixed preflight selects free identity and only reads secrets after stable session' {
    $f=Identity-Fake;$c=New-GcuConnectionContext $f.boundary
    Assert ($c.clientId -ceq 'fake-free-1');Assert ($c.username -ceq 'fake-user');Assert ($f.state.secrets -eq 2)
    Assert ($c.identity -cmatch '\A[0-9A-F]{64}\z');Assert ($f.state.calls -eq 2)
}
Check 'admin source registry and UI rejection occur before secret reads' {
    foreach($kind in @('admin','source','registry','ui','changed')){
        $f=Identity-Fake
        switch($kind){admin{$f.state.admin=$false}source{$f.state.badSource=$true}registry{$f.state.registry=1}ui{$f.state.snapshot.OfficialUiOpen=$true}changed{$f.state.change=$true}}
        Assert-Rejected {New-GcuConnectionContext $f.boundary};Assert ($f.state.secrets -eq 0)
    }
}
Check 'same session excluding only exact own tuple retains initial identity' {
    $f=Identity-Fake;$c=New-GcuConnectionContext $f.boundary;$own=Own-Connection $f
    $actual=Read-GcuConnectionIdentity -Context $c -OwnEndpoint $own
    Assert ($actual -ceq $c.identity);Assert ($f.state.secrets -eq 2)
}
Check 'extra client or changed own peer rejects identity' {
    foreach($kind in @('extra','peer','missing','ui')){
        $f=Identity-Fake;$c=New-GcuConnectionContext $f.boundary;$own=Own-Connection $f
        switch($kind){extra{$f.state.snapshot.Connections+= $f.state.snapshot.Connections[3]}peer{$f.state.snapshot.Connections[4].ProcessId=123}missing{$f.state.snapshot.Connections=$f.state.snapshot.Connections[0..3]}ui{$f.state.snapshot.OfficialUiOpen=$true}}
        Assert-Rejected {Read-GcuConnectionIdentity -Context $c -OwnEndpoint $own}
    }
}
Check 'changed process instance or source remains rejected even if it returns later' {
    $f=Identity-Fake;$c=New-GcuConnectionContext $f.boundary;$own=Own-Connection $f
    $f.state.processStart='different';Assert-Rejected {Read-GcuConnectionIdentity $c $own}
    $f.state.processStart='2026-12-04T00:00:00Z';Assert-Rejected {Read-GcuConnectionIdentity $c $own}
    $f=Identity-Fake;$c=New-GcuConnectionContext $f.boundary;$own=Own-Connection $f
    $f.state.badSource=$true;Assert-Rejected {Read-GcuConnectionIdentity $c $own}
}
Check 'boundary exception text never escapes to the diagnostic caller' {
    $f=Identity-Fake;$f.boundary.ReadLiteral={throw 'never-log-secret'}
    try{New-GcuConnectionContext $f.boundary;throw 'expected rejection'}catch{Assert ($_.Exception.Message -notmatch 'never-log-secret|expected rejection')}
}
foreach($expected in @('requires_admin','source_mismatch','branch_mismatch','official_ui_open','client_conflict','service_unavailable','process_instance_unavailable','process_instance_changed')){
    Check ("preflight retains $expected before any credential read") {
        $f=Identity-Fake;$state=$f.state
        switch($expected){
            requires_admin {$state.admin=$false}
            source_mismatch {$state.snapshot.Connections[0].Path='CONNECTION_FAKE_SECRET/listener.exe'}
            branch_mismatch {$state.registry=1}
            official_ui_open {$state.snapshot.OfficialUiOpen=$true}
            client_conflict {$state.snapshot.Connections[1].Path='CONNECTION_FAKE_SECRET/client.exe'}
            service_unavailable {$f.boundary.ReadSession={throw 'CONNECTION_FAKE_SECRET session path password'}}
            process_instance_unavailable {$f.boundary.ReadProcessStart={throw 'CONNECTION_FAKE_SECRET process path password'}}
            process_instance_changed {$f.boundary.ReadProcessStart={param($processId)if($state.calls -gt 1){'CONNECTION_FAKE_SECRET changed'}else{$state.processStart}}.GetNewClosure()}
        }
        $failure=$null;try{New-GcuConnectionContext $f.boundary|Out-Null}catch{$failure=$_}
        Assert ($null -ne $failure -and $state.secrets -eq 0)
        Assert ($failure.Exception.GetType().FullName -ceq 'System.Management.Automation.RuntimeException')
        Assert ($failure.Exception.Data['GcuPreflightCode'] -ceq $expected)
        Assert ($failure.Exception.Message -ceq ('Connection preflight rejected: '+$expected))
        Assert ([IO.Path]::GetFileName($failure.InvocationInfo.ScriptName) -ceq 'ConnectionIdentity.ps1')
        Assert (($failure.Exception.ToString()) -notmatch 'CONNECTION_FAKE_SECRET|never-log-password|fake-user')
    }
}
foreach($expected in @('source_mismatch','official_ui_open','client_conflict','service_unavailable')){
    Check ("second session gate retains $expected before credentials") {
        $f=Identity-Fake;$state=$f.state;$code=$expected
        $f.boundary.ReadSession={
            $state.calls++
            if($state.calls -eq 2){
                switch($code){
                    source_mismatch {$state.snapshot.Connections[0].Path='CONNECTION_FAKE_SECRET/listener.exe'}
                    official_ui_open {$state.snapshot.OfficialUiOpen=$true}
                    client_conflict {$state.snapshot.Connections[1].Path='CONNECTION_FAKE_SECRET/client.exe'}
                    service_unavailable {$state.snapshot.Connections=@()}
                }
            }
            $state.snapshot
        }.GetNewClosure()
        $failure=$null;try{New-GcuConnectionContext $f.boundary|Out-Null}catch{$failure=$_}
        Assert ($null -ne $failure -and $state.calls -eq 2 -and $state.secrets -eq 0)
        Assert ($failure.Exception.Data['GcuPreflightCode'] -ceq $expected)
        Assert ($failure.Exception.Message -ceq ('Connection preflight rejected: '+$expected))
    }
}
Check 'empty or blank process instance is unavailable without reading credentials' {
    foreach($start in @($null,'',' ')){
        $f=Identity-Fake;$f.state.processStart=$start
        $failure=$null;try{New-GcuConnectionContext $f.boundary|Out-Null}catch{$failure=$_}
        Assert ($null -ne $failure -and $f.state.secrets -eq 0)
        Assert ($failure.Exception.Data['GcuPreflightCode'] -ceq 'process_instance_unavailable')
    }
}
Check 'preflight sanitizes boundary failures without exposing their message' {
    foreach($scenario in @(
        @{boundary='IsAdministrator';code='unexpected_error'},@{boundary='ReadSource';code='source_mismatch'},
        @{boundary='ReadRegistry';code='branch_mismatch'},@{boundary='ReadLiteral';code='source_mismatch'})){
        $f=Identity-Fake;$f.boundary[$scenario.boundary]={throw 'CONNECTION_FAKE_SECRET C:\private\credentials.txt password'}
        $failure=$null;try{New-GcuConnectionContext $f.boundary|Out-Null}catch{$failure=$_}
        Assert ($null -ne $failure -and $f.state.secrets -eq 0)
        Assert ($failure.Exception.Data['GcuPreflightCode'] -ceq $scenario.code)
        Assert ($failure.Exception.Message -ceq ('Connection preflight rejected: '+$scenario.code))
        Assert (($failure.Exception.ToString()) -notmatch 'CONNECTION_FAKE_SECRET|private|credentials|password')
    }
}
Check 'preflight accepts only exact case whitelist reply codes' {
    function Invoke-GcuOffsetProbeCore {param($Boundary,[switch]$CpuPl)@{code=$replyCode}}
    foreach($replyCode in @('requires_admin','source_mismatch','service_unavailable','official_ui_open','client_conflict','branch_mismatch',
        'process_instance_unavailable','process_instance_changed','query_failed','query_unconfirmed','unexpected_error',
        'OFFICIAL_UI_OPEN','official_ui_open ','CONNECTION_FAKE_SECRET C:\private\credentials.txt',$null)){
        $f=Identity-Fake;$failure=$null;try{New-GcuConnectionContext $f.boundary|Out-Null}catch{$failure=$_}
        $wanted=if($replyCode -cin @('OFFICIAL_UI_OPEN','official_ui_open ','CONNECTION_FAKE_SECRET C:\private\credentials.txt',$null)){'unexpected_error'}else{$replyCode}
        Assert ($null -ne $failure -and $f.state.secrets -eq 0)
        Assert ($failure.Exception.Data['GcuPreflightCode'] -ceq $wanted)
        Assert ($failure.Exception.Message -ceq ('Connection preflight rejected: '+$wanted))
    }
}
Finish-Tests
