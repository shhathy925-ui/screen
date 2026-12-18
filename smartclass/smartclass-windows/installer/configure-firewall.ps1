# SMARTCLASS Offline Local Network Setup Script (Run as Administrator on Windows Smartboard)
# Grants URLACL reservation for the local WebSocket signaling port and allows local LAN/Hotspot firewall traffic.

param(
    [int]$SignalingPort = 8765,
    [int]$HttpFilePort = 8766,
    [int]$DiscoveryPort = 8767
)

Write-Host "Configuring SMARTCLASS local offline ports ($SignalingPort, $HttpFilePort, $DiscoveryPort)..." -ForegroundColor Cyan

# Allow non-admin SMARTCLASS desktop sessions to bind HttpListener on all local LAN/Hotspot interfaces
netsh http delete urlacl url="http://+:$SignalingPort/signal/" 2>$null | Out-Null
netsh http add urlacl url="http://+:$SignalingPort/signal/" user="Everyone"

netsh http delete urlacl url="http://+:$HttpFilePort/assets/" 2>$null | Out-Null
netsh http add urlacl url="http://+:$HttpFilePort/assets/" user="Everyone"

# Windows Defender Firewall inbound rules (Private & Domain networks only)
New-NetFirewallRule -DisplayName "SMARTCLASS Local Signaling (TCP $SignalingPort)" `
    -Direction Inbound -Protocol TCP -LocalPort $SignalingPort -Action Allow -Profile Private,Domain -ErrorAction SilentlyContinue | Out-Null

New-NetFirewallRule -DisplayName "SMARTCLASS Local File Transfer (TCP $HttpFilePort)" `
    -Direction Inbound -Protocol TCP -LocalPort $HttpFilePort -Action Allow -Profile Private,Domain -ErrorAction SilentlyContinue | Out-Null

New-NetFirewallRule -DisplayName "SMARTCLASS Local Discovery (UDP $DiscoveryPort)" `
    -Direction Inbound -Protocol UDP -LocalPort $DiscoveryPort -Action Allow -Profile Private,Domain -ErrorAction SilentlyContinue | Out-Null

Write-Host "SMARTCLASS local firewall and URLACL configuration complete." -ForegroundColor Green
