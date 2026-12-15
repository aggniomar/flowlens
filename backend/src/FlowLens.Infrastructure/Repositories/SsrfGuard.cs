using System.Net;
using System.Net.Sockets;

namespace FlowLens.Infrastructure.Repositories;

/// <summary>
/// Anti-SSRF protection of the probe. A user can paste any host, so before opening a connection the host is resolved
/// and refused if one of its addresses is private, local, reserved or the cloud metadata service (169.254.169.254).
/// The check runs at connection time, on the addresses actually used, so a DNS name cannot swap to a private address
/// between the check and the call.
/// </summary>
public static class SsrfGuard
{
    /// <summary>Use as <see cref="SocketsHttpHandler.ConnectCallback"/>.</summary>
    public static async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
    {
        var host = context.DnsEndPoint.Host;
        var addresses = IPAddress.TryParse(host, out var literal)
            ? [literal]
            : await Dns.GetHostAddressesAsync(host, cancellationToken);

        if (addresses.Length == 0 || !addresses.All(IsPublic))
        {
            throw new BlockedAddressException($"The host '{host}' resolves to an address that is not allowed.");
        }

        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(addresses, context.DnsEndPoint.Port, cancellationToken);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    /// <summary>True only for globally routable unicast addresses.</summary>
    public static bool IsPublic(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        return address.AddressFamily switch
        {
            AddressFamily.InterNetwork => IsPublicIPv4(address.GetAddressBytes()),
            AddressFamily.InterNetworkV6 => IsPublicIPv6(address),
            _ => false,
        };
    }

    private static bool IsPublicIPv4(byte[] b) => !(
        b[0] == 0                                       // 0.0.0.0/8 "this network"
        || b[0] == 10                                   // 10.0.0.0/8 private
        || b[0] == 127                                  // loopback
        || (b[0] == 100 && b[1] >= 64 && b[1] <= 127)   // 100.64.0.0/10 carrier-grade NAT
        || (b[0] == 169 && b[1] == 254)                 // link-local, cloud metadata
        || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)    // 172.16.0.0/12 private
        || (b[0] == 192 && b[1] == 0 && b[2] is 0 or 2) // IETF protocol assignments, TEST-NET-1
        || (b[0] == 192 && b[1] == 168)                 // 192.168.0.0/16 private
        || (b[0] == 198 && b[1] is 18 or 19)            // benchmarking
        || (b[0] == 198 && b[1] == 51 && b[2] == 100)   // TEST-NET-2
        || (b[0] == 203 && b[1] == 0 && b[2] == 113)    // TEST-NET-3
        || b[0] >= 224);                                // multicast, reserved, broadcast

    private static bool IsPublicIPv6(IPAddress address)
    {
        var b = address.GetAddressBytes();
        return !(
            IPAddress.IPv6Loopback.Equals(address)
            || IPAddress.IPv6Any.Equals(address)
            || address.IsIPv6LinkLocal
            || address.IsIPv6SiteLocal
            || address.IsIPv6Multicast
            || (b[0] & 0xFE) == 0xFC                     // fc00::/7 unique local
            || (b[0] == 0x00 && b[1] == 0x64 && b[2] == 0xFF && b[3] == 0x9B)); // 64:ff9b::/96 NAT64 (embeds IPv4)
    }
}
