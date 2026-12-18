using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json;
using QRCoder;

namespace PocketDeck.Desktop.Services;

public static class NetworkHelper
{
    public static (string Primary, List<string> All) GetLanIpv4Addresses()
    {
        var ranked = new List<(int Score, string Ip)>();

        foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (ni.OperationalStatus != OperationalStatus.Up) continue;
            if (ni.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;

            var nameDesc = $"{ni.Name} {ni.Description}".ToLowerInvariant();
            var isVirtual = nameDesc.Contains("virtual") || nameDesc.Contains("vethernet") ||
                            nameDesc.Contains("vmware") || nameDesc.Contains("vbox") ||
                            nameDesc.Contains("wsl") || nameDesc.Contains("docker") ||
                            nameDesc.Contains("hyper-v") || nameDesc.Contains("tailscale") ||
                            nameDesc.Contains("zerotier") || nameDesc.Contains("hamachi");

            var props = ni.GetIPProperties();
            var hasGateway = props.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork);

            foreach (var ua in props.UnicastAddresses)
            {
                if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                var ip = ua.Address.ToString();
                if (ip.StartsWith("169.254.")) continue;

                var score = 0;
                if (!isVirtual) score += 50;
                if (hasGateway) score += 30;
                if (ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) score += 15;
                if (ni.NetworkInterfaceType == NetworkInterfaceType.Ethernet) score += 12;
                if (ip.StartsWith("192.168.")) score += 10;
                else if (ip.StartsWith("10.")) score += 8;

                ranked.Add((score, ip));
            }
        }

        var ordered = ranked
            .OrderByDescending(x => x.Score)
            .Select(x => x.Ip)
            .Distinct()
            .ToList();

        var primary = ordered.FirstOrDefault() ?? "127.0.0.1";
        return (primary, ordered.Count > 0 ? ordered : new List<string> { "127.0.0.1" });
    }

    public static string BuildQrPayload(string deviceName, string host, int port, string token)
    {
        return JsonSerializer.Serialize(new
        {
            v = 1,
            name = deviceName,
            host,
            port,
            token
        });
    }

    public static byte[] GenerateQrPng(string payload)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.M);
        var png = new PngByteQRCode(data);
        return png.GetGraphic(10, new byte[] { 15, 18, 25, 255 }, new byte[] { 248, 250, 252, 255 });
    }

    public static bool IsLoopback(IPAddress? ip)
    {
        if (ip is null) return false;
        if (IPAddress.IsLoopback(ip)) return true;
        if (ip.IsIPv4MappedToIPv6 && IPAddress.IsLoopback(ip.MapToIPv4())) return true;
        return false;
    }
}
