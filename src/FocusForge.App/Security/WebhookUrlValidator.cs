#nullable enable

using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;

namespace FocusForge.App.Security;

/// <summary>
/// Validates webhook URLs to ensure they use HTTPS and do not target
/// private/reserved IP ranges (SSRF protection).
/// </summary>
public static class WebhookUrlValidator
{
    /// <summary>
    /// Validates a webhook URL.
    /// </summary>
    /// <param name="url">The URL to validate.</param>
    /// <param name="allowPrivateIps">
    /// When <c>true</c>, private/reserved IP checks are skipped (useful for
    /// local development only).
    /// </param>
    /// <returns>A tuple indicating validity and an optional error message.</returns>
    public static (bool IsValid, string? ErrorMessage) ValidateUrl(string? url, bool allowPrivateIps = false)
    {
        if (string.IsNullOrWhiteSpace(url))
            return (false, "Webhook URL must not be empty.");

        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri))
            return (false, "Webhook URL is not a valid absolute URI.");

        if (!string.Equals(uri.Scheme, "https", StringComparison.OrdinalIgnoreCase))
            return (false, "Webhook URL must use HTTPS.");

        string host = uri.Host;

        if (!allowPrivateIps)
        {
            // Block well-known localhost names before DNS resolution.
            if (string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase))
                return (false, "Webhook URL must not target localhost.");

            IPAddress[] addresses;
            try
            {
                addresses = Dns.GetHostAddresses(host);
            }
            catch (SocketException)
            {
                return (false, $"Unable to resolve hostname '{host}'.");
            }
            catch (Exception ex)
            {
                return (false, $"DNS resolution failed for '{host}': {ex.Message}");
            }

            if (addresses.Length == 0)
                return (false, $"Hostname '{host}' resolved to no addresses.");

            foreach (IPAddress address in addresses)
            {
                if (IsPrivateOrReserved(address))
                {
                    return (false, $"Webhook URL must not target a private or reserved IP address ({address}).");
                }
            }
        }

        return (true, null);
    }

    /// <summary>
    /// Determines whether an IP address falls within a private or reserved range.
    /// Blocked ranges: loopback (127.x.x.x, ::1), 10.x.x.x, 172.16-31.x.x,
    /// 192.168.x.x, 169.254.x.x (link-local), and IPv6 link-local (fe80::/10).
    /// </summary>
    private static bool IsPrivateOrReserved(IPAddress address)
    {
        if (IPAddress.IsLoopback(address))
            return true;

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            // Map IPv6-mapped IPv4 addresses back to IPv4 for consistent checks.
            if (address.IsIPv4MappedToIPv6)
            {
                address = address.MapToIPv4();
            }
            else
            {
                // IPv6 link-local fe80::/10
                byte[] bytes = address.GetAddressBytes();
                if (bytes[0] == 0xFE && (bytes[1] & 0xC0) == 0x80)
                    return true;

                // IPv6 unique local fc00::/7
                if ((bytes[0] & 0xFE) == 0xFC)
                    return true;

                return false;
            }
        }

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            byte[] bytes = address.GetAddressBytes();

            // 127.0.0.0/8 (loopback)
            if (bytes[0] == 127)
                return true;

            // 10.0.0.0/8
            if (bytes[0] == 10)
                return true;

            // 172.16.0.0/12
            if (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
                return true;

            // 192.168.0.0/16
            if (bytes[0] == 192 && bytes[1] == 168)
                return true;

            // 169.254.0.0/16 (link-local)
            if (bytes[0] == 169 && bytes[1] == 254)
                return true;

            // 0.0.0.0
            if (bytes.All(b => b == 0))
                return true;
        }

        return false;
    }
}
