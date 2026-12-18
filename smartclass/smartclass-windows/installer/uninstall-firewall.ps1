# SMARTCLASS Offline Local Network Cleanup Script (Executed automatically on uninstall)
param(
    [int]$SignalingPort = 8765,
    [int]$HttpFilePort = 8766,
    [int]$DiscoveryPort = 8767
)

netsh http delete urlacl url="http://+:$SignalingPort/signal/" 2>$null | Out-Null
netsh http delete urlacl url="http://+:$HttpFilePort/assets/" 2>$null | Out-Null

Remove-NetFirewallRule -DisplayName "SMARTCLASS Local Signaling (TCP $SignalingPort)" -ErrorAction SilentlyContinue | Out-Null
Remove-NetFirewallRule -DisplayName "SMARTCLASS Local File Transfer (TCP $HttpFilePort)" -ErrorAction SilentlyContinue | Out-Null
Remove-NetFirewallRule -DisplayName "SMARTCLASS Local Discovery (UDP $DiscoveryPort)" -ErrorAction SilentlyContinue | Out-Null
