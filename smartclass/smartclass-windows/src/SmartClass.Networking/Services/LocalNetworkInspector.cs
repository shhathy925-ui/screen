using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace SmartClass.Networking.Services;

public interface ILocalNetworkInspector
{
    IReadOnlyList<string> GetActiveLocalIpv4Addresses();
    string? GetPreferredLocalIpv4Address();
}

/// <summary>
/// Inspects local network adapters completely offline (no external DNS/UDP probes)
/// to find the classroom Wi-Fi, Ethernet, or Windows Mobile Hotspot IPv4 address.
/// </summary>
public sealed class LocalNetworkInspector : ILocalNetworkInspector
{
    public IReadOnlyList<string> GetActiveLocalIpv4Addresses()
    {
        var candidates = new List<(int Priority, string Ip)>();

        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up)
            {
                continue;
            }

            if (nic.NetworkInterfaceType is NetworkInterfaceType.Loopback
                or NetworkInterfaceType.Tunnel)
            {
                continue;
            }

            string desc = nic.Description.ToLowerInvariant();
            if (desc.Contains("virtual") || desc.Contains("vmware") || desc.Contains("hyper-v") || desc.Contains("vethernet"))
            {
                // Still allow Windows Mobile Hotspot ("Microsoft Wi-Fi Direct Virtual Adapter")
                if (!desc.Contains("wi-fi direct"))
                {
                    continue;
                }
            }

            IPInterfaceProperties props;
            try
            {
                props = nic.GetIPProperties();
            }
            catch
            {
                continue;
            }

            foreach (var unicast in props.UnicastAddresses)
            {
                if (unicast.Address.AddressFamily != AddressFamily.InterNetwork)
                {
                    continue;
                }

                byte[] bytes = unicast.Address.GetAddressBytes();
                // Skip loopback (127.x.x.x) and APIPA link-local (169.254.x.x)
                if (bytes[0] == 127 || (bytes[0] == 169 && bytes[1] == 254))
                {
                    continue;
                }

                int priority = ComputePriority(nic, bytes, desc);
                candidates.Add((priority, unicast.Address.ToString()));
            }
        }

        return candidates
            .OrderByDescending(c => c.Priority)
            .Select(c => c.Ip)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    public string? GetPreferredLocalIpv4Address() => GetActiveLocalIpv4Addresses().FirstOrDefault();

    private static int ComputePriority(NetworkInterface nic, byte[] ipv4, string descLower)
    {
        int score = 0;

        // Windows Mobile Hotspot default subnet (192.168.137.x) or Wi-Fi Direct
        if (descLower.Contains("wi-fi direct") || (ipv4[0] == 192 && ipv4[1] == 168 && ipv4[2] == 137))
        {
            score += 100;
        }

        if (nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
        {
            score += 80;
        }
        else if (nic.NetworkInterfaceType == NetworkInterfaceType.Ethernet)
        {
            score += 60;
        }

        // Prefer RFC1918 private LAN addresses
        bool isPrivate = ipv4[0] == 10
            || (ipv4[0] == 172 && ipv4[1] >= 16 && ipv4[1] <= 31)
            || (ipv4[0] == 192 && ipv4[1] == 168);

        if (isPrivate)
        {
            score += 40;
        }

        return score;
    }
}
