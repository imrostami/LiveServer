using System.Net;
using System.Net.Sockets;

namespace LiveServer.Infrastructure;

public static class ServerAddresses
{
    public static string GetLocalUrl(int port)
    {
        return "http://localhost:" + port;
    }

    public static IReadOnlyList<string> GetNetworkUrls(int port)
    {
        return Dns.GetHostAddresses(Dns.GetHostName())
            .Where(address =>
                address.AddressFamily == AddressFamily.InterNetwork
                && !IPAddress.IsLoopback(address))
            .Select(address => "http://" + address + ":" + port)
            .Distinct()
            .ToList();
    }
}
