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
Finish-Tests
