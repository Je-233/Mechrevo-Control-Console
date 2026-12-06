#Requires -Version 7.5
function New-GcuSocketTransport {
    param([scriptblock]$Connect={param($timeout)
        $client=[Net.Sockets.TcpClient]::new([Net.Sockets.AddressFamily]::InterNetwork)
        $cancel=[Threading.CancellationTokenSource]::new($timeout)
        try {$client.ConnectAsync('127.0.0.1',13688,$cancel.Token).GetAwaiter().GetResult();return $client}
        catch {$client.Dispose();throw 'Local service connection failed.'}
        finally {$cancel.Dispose()}
    })
    $state=@{client=$null;attempted=$false;closed=$false}
    return @{
        Write={param([byte[]]$bytes,[int]$timeout)
            if($state.closed -or $timeout -le 0){throw 'Transport unavailable.'}
            $clock=[Diagnostics.Stopwatch]::StartNew()
            if($null -eq $state.client){
                if($state.attempted){throw 'Transport connection already attempted.'}
                $state.attempted=$true;$state.client=& $Connect $timeout
            }
            $remaining=$timeout-[int]$clock.ElapsedMilliseconds
            if($remaining -le 0){throw 'Transport write deadline.'}
            $stream=$state.client.GetStream();$stream.WriteTimeout=$remaining
            $stream.Write($bytes,0,$bytes.Length)
        }.GetNewClosure()
        Read={param([int]$timeout)
            if($state.closed -or $null -eq $state.client -or $timeout -lt 0 -or $timeout -gt 25000){throw 'Transport unavailable.'}
            $watch=[Diagnostics.Stopwatch]::StartNew()
            if(-not $state.client.Client.Poll($timeout*1000,[Net.Sockets.SelectMode]::SelectRead)){return ,([byte[]]@())}
            $stream=$state.client.GetStream();$stream.ReadTimeout=[Math]::Max(1,$timeout-[int]$watch.ElapsedMilliseconds)
            $buffer=[byte[]]::new(65536);$count=$stream.Read($buffer,0,$buffer.Length)
            if($count -eq 0){return $null}
            return ,([byte[]]$buffer[0..($count-1)])
        }.GetNewClosure()
        OwnEndpoint={
            if($null -eq $state.client -or $state.closed){return $null}
            $socket=$state.client.Client
            return @{localAddress=$socket.LocalEndPoint.Address.ToString();localPort=$socket.LocalEndPoint.Port;remoteAddress=$socket.RemoteEndPoint.Address.ToString();remotePort=$socket.RemoteEndPoint.Port;processId=$PID}
        }.GetNewClosure()
        Clock={[Diagnostics.Stopwatch]::GetElapsedTime(0).Ticks}
        Utc={[DateTimeOffset]::UtcNow}
        Close={if(-not $state.closed){$state.closed=$true;if($null -ne $state.client){$state.client.Dispose()}}}.GetNewClosure()
    }
}
