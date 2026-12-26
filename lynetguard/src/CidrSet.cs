using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;

namespace lynetguard
{
    /// <summary>
    /// A set of IPv4 and IPv6 CIDR ranges. Invalid strings are skipped by the loader, not thrown
    /// from Contains.
    /// </summary>
    public sealed class CidrSet
    {
        readonly List<CidrRange> ranges = new List<CidrRange>();

        public int Count => ranges.Count;

        public static bool TryParse(string cidr, out CidrRange range)
        {
            range = default;
            if (string.IsNullOrWhiteSpace(cidr)) return false;

            string text = cidr.Trim();
            int slash = text.IndexOf('/');
            string addressText = slash < 0 ? text : text.Substring(0, slash);
            if (!IPAddress.TryParse(addressText, out IPAddress address)) return false;
            if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();

            int maxPrefix = address.AddressFamily == AddressFamily.InterNetwork ? 32 : 128;
            int prefix = maxPrefix;
            if (slash >= 0) {
                if (!int.TryParse(text.Substring(slash + 1), out prefix)) return false;
                if (prefix < 0 || prefix > maxPrefix) return false;
            }

            range = new CidrRange(address, prefix);
            return true;
        }

        public void Add(CidrRange range)
        {
            ranges.Add(range);
        }

        public bool Contains(string normalizedAddress)
        {
            if (!IPAddress.TryParse(normalizedAddress, out IPAddress address)) return false;
            if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();

            for (int i = 0; i < ranges.Count; i++) {
                if (ranges[i].Contains(address)) return true;
            }

            return false;
        }
    }

    public readonly struct CidrRange
    {
        readonly byte[] network;
        readonly int prefixLength;
        readonly AddressFamily family;

        public CidrRange(IPAddress address, int prefixLength)
        {
            family = address.AddressFamily;
            this.prefixLength = prefixLength;
            network = address.GetAddressBytes();
            ApplyMask(network, prefixLength);
        }

        public bool Contains(IPAddress address)
        {
            if (address.AddressFamily != family) return false;

            byte[] candidate = address.GetAddressBytes();
            ApplyMask(candidate, prefixLength);
            if (candidate.Length != network.Length) return false;

            for (int i = 0; i < network.Length; i++) {
                if (candidate[i] != network[i]) return false;
            }

            return true;
        }

        static void ApplyMask(byte[] bytes, int prefixLength)
        {
            int fullBytes = prefixLength / 8;
            int remain = prefixLength % 8;

            for (int i = fullBytes + (remain > 0 ? 1 : 0); i < bytes.Length; i++) {
                bytes[i] = 0;
            }

            if (remain > 0 && fullBytes < bytes.Length) {
                bytes[fullBytes] = (byte)(bytes[fullBytes] & (0xFF << (8 - remain)));
            }
        }
    }
}
