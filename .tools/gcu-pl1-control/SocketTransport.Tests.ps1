. (Join-Path $PSScriptRoot 'TestSupport.ps1')
$source=Join-Path $PSScriptRoot 'SocketTransport.ps1';if(Test-Path $source){. $source}
function Socket-Fake {
    $s=@{connects=0;closed=0;writes=0;timeout=0;readable=$false;eof=$false;fail=$false}
    $socket=[pscustomobject]@{state=$s;LocalEndPoint=[pscustomobject]@{Address='127.0.0.1';Port=41000};RemoteEndPoint=[pscustomobject]@{Address='127.0.0.1';Port=13688}}
    $socket|Add-Member ScriptMethod Poll {param($timeout,$mode)$this.state.timeout=$timeout;return $this.state.readable}
    $stream=[pscustomobject]@{state=$s;ReadTimeout=0;WriteTimeout=0}
    $stream|Add-Member ScriptMethod Read {param($bytes,$offset,$length)if($this.state.eof){return 0};$bytes[0]=42;return 1}
    $stream|Add-Member ScriptMethod Write {param($bytes,$offset,$length)$this.state.writes++;if($this.state.fail){throw 'send failed'}}
    $client=[pscustomobject]@{state=$s;Client=$socket;stream=$stream}
    $client|Add-Member ScriptMethod GetStream {return $this.stream}
    $client|Add-Member ScriptMethod Dispose {$this.state.closed++}
    $connect={param($timeout)$s.connects++;$s.timeout=$timeout;return $client}.GetNewClosure()
    return @{state=$s;transport=(New-GcuSocketTransport -Connect $connect)}
}
Check 'constructor is lazy and one connection serves all operations' {
    $f=Socket-Fake;Assert ($f.state.connects -eq 0)
    & $f.transport.Write ([byte[]]@(1,2)) 500
    & $f.transport.Write ([byte[]]@(3)) 500
    Assert ($f.state.connects -eq 1 -and $f.state.writes -eq 2)
    $e=& $f.transport.OwnEndpoint;Assert ($e.localPort -eq 41000 -and $e.remotePort -eq 13688)
    & $f.transport.Close;& $f.transport.Close;Assert ($f.state.closed -eq 1)
}
Check 'poll timeout is empty bytes while EOF is null' {
    $f=Socket-Fake;& $f.transport.Write ([byte[]]@(1)) 500
    $b=& $f.transport.Read 0;Assert ($b -is [byte[]] -and $b.Length -eq 0);Assert ($f.state.timeout -eq 0)
    $f.state.readable=$true;$b=& $f.transport.Read 100;Assert ($b -is [byte[]] -and $b[0] -eq 42)
    $f.state.eof=$true;$b=& $f.transport.Read 100;Assert ($null -eq $b);& $f.transport.Close
}
Check 'read before connect and any operation after close cannot reconnect' {
    $f=Socket-Fake;Assert-Rejected {& $f.transport.Read 100};Assert ($f.state.connects -eq 0)
    & $f.transport.Close;Assert-Rejected {& $f.transport.Write ([byte[]]@(1)) 500};Assert ($f.state.connects -eq 0)
}
Check 'connection failure is attempted only once' {
    $s=@{calls=0};$t=New-GcuSocketTransport -Connect {param($timeout)$s.calls++;throw 'synthetic connect failure'}.GetNewClosure()
    Assert-Rejected {& $t.Write ([byte[]]@(1)) 500};Assert-Rejected {& $t.Write ([byte[]]@(1)) 500};Assert ($s.calls -eq 1)
    & $t.Close
}
Check 'monotonic clock reports 100ns units' {
    $f=Socket-Fake;$a=& $f.transport.Clock;$utc=& $f.transport.Utc;$b=& $f.transport.Clock
    Assert ($a -is [long] -and $b -ge $a);Assert ($utc -is [DateTimeOffset]);& $f.transport.Close
}
Finish-Tests
