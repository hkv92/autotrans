$host_name = "stt-rt.soniox.com"
$port = 443

Write-Host "=== TLS handshake timing (5 lan) ==="
for ($i=1; $i -le 5; $i++) {
    $t = Measure-Command {
        try {
            $tcp = New-Object System.Net.Sockets.TcpClient($host_name, $port)
            $ssl = New-Object System.Net.Security.SslStream($tcp.GetStream(), $false,
                ({ param($s,$c,$ch,$e) $true }))
            $ssl.AuthenticateAsClient($host_name)
            $ssl.Close()
            $tcp.Close()
        } catch { Write-Host "  Error: $_" }
    }
    $ms = [math]::Round($t.TotalMilliseconds)
    Write-Host "  Lan $i (TCP+TLS): ${ms}ms"
}
Write-Host ""
Write-Host "=== So sanh ==="
Write-Host "  TCP only:    ~28ms"
Write-Host "  TCP+TLS:     xem o tren"
Write-Host "  WS (Rust):   ~735ms  (tu bench truoc)"
Write-Host ""
Write-Host "  Neu TCP+TLS .NET ~ 100-150ms → TLS trong Rust (native-tls) bi overhead"
Write-Host "  Neu TCP+TLS .NET ~ 700ms     → TLS cham la do mang/server"
