$ip = "104.20.38.249"
$port = 443

Write-Host "=== TCP handshake (10 lan) ===" 
$tcpTimes = @()
for ($i=1; $i -le 10; $i++) {
    $t = Measure-Command {
        $c = New-Object System.Net.Sockets.TcpClient
        try { $c.Connect($ip, $port) } catch {}
        $c.Close()
    }
    $ms = [math]::Round($t.TotalMilliseconds)
    $tcpTimes += $ms
    Write-Host "  Lan $i`: ${ms}ms"
}
$avg = [math]::Round(($tcpTimes | Measure-Object -Average).Average)
$min = ($tcpTimes | Measure-Object -Minimum).Minimum
Write-Host "  Trung binh: ${avg}ms  |  Min: ${min}ms"
Write-Host ""

Write-Host "=== DNS lookup (5 lan) ==="
$dnsTimes = @()
for ($i=1; $i -le 5; $i++) {
    $t = Measure-Command { [System.Net.Dns]::GetHostAddresses("stt-rt.soniox.com") | Out-Null }
    $ms = [math]::Round($t.TotalMilliseconds)
    $dnsTimes += $ms
    Write-Host "  Lan $i`: ${ms}ms"
}
$avgDns = [math]::Round(($dnsTimes | Measure-Object -Average).Average)
Write-Host "  Trung binh: ${avgDns}ms"
Write-Host ""

Write-Host "=== Phan tich ==="
Write-Host "  IP Soniox: $ip (Cloudflare CDN)"
if ($avg -lt 50) {
    Write-Host "  Ket luan: SERVER GAN (<50ms) - WS 735ms chu yeu la TLS overhead"
    Write-Host "  => Giai phap 2 (song song) la du, pre-connect it loi ich hon"
} elseif ($avg -lt 150) {
    Write-Host "  Ket luan: SERVER TRUNG BINH (50-150ms)"
    Write-Host "  => Ca 2 giai phap deu co loi, nen lam song song truoc"
} else {
    Write-Host "  Ket luan: SERVER XA (>150ms) - do tre mang la chu yeu"
    Write-Host "  => Pre-connect la bat buoc de co trai nghiem tot"
}

Write-Host ""
Write-Host "=== Chi tiet IP ==="
Resolve-DnsName stt-rt.soniox.com -Type A | Select-Object Name, IPAddress, TTL | Format-Table
