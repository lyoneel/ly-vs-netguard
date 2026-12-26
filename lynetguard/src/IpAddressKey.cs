using System;
using System.Net;
using System.Net.Sockets;

namespace lynetguard
{
    /// <summary>
    /// Canonical address strings for every match path. Dual-mode sockets print IPv4 clients as
    /// ::ffff:a.b.c.d, so a rule written as IPv4 would miss unless the mapped form is folded first.
    /// </summary>
    public static class IpAddressKey
    {
        public static string Normalize(string address)
        {
            if (string.IsNullOrWhiteSpace(address)) return "";

            string trimmed = address.Trim();
            if (trimmed.StartsWith("[", StringComparison.Ordinal) && trimmed.EndsWith("]", StringComparison.Ordinal)) {
                trimmed = trimmed.Substring(1, trimmed.Length - 2);
            }

            if (!IPAddress.TryParse(trimmed, out IPAddress parsed)) return trimmed;

            if (parsed.IsIPv4MappedToIPv6) parsed = parsed.MapToIPv4();

            return parsed.ToString();
        }

        public static bool IsLoopback(string normalizedAddress)
        {
            if (!IPAddress.TryParse(normalizedAddress, out IPAddress parsed)) return false;
            if (parsed.IsIPv4MappedToIPv6) parsed = parsed.MapToIPv4();
            return IPAddress.IsLoopback(parsed);
        }

        public static bool IsLan(string normalizedAddress)
        {
            if (!IPAddress.TryParse(normalizedAddress, out IPAddress parsed)) return false;
            if (parsed.IsIPv4MappedToIPv6) parsed = parsed.MapToIPv4();
            if (parsed.AddressFamily != AddressFamily.InterNetwork) return false;

            byte[] bytes = parsed.GetAddressBytes();
            if (bytes[0] == 10) return true;
            if (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) return true;
            if (bytes[0] == 192 && bytes[1] == 168) return true;
            return false;
        }
    }
}
