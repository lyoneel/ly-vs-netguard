using System;
using System.Collections.Generic;

namespace lynetguard
{
    /// <summary>
    /// Chat line for a blocked accept, plus the in-memory set that keeps that line to once per
    /// normalized IP for the process lifetime.
    /// </summary>
    public sealed class BlockAnnounce
    {
        readonly object gate = new object();
        readonly HashSet<string> claimed = new HashSet<string>(StringComparer.Ordinal);

        public static string Format(string normalizedIp, string country)
        {
            string code = string.IsNullOrWhiteSpace(country) ? "unknown" : country.Trim();
            return "lynetguard: blocked " + normalizedIp + " from " + code;
        }

        public bool TryClaim(string normalizedIp)
        {
            if (string.IsNullOrEmpty(normalizedIp)) return false;

            lock (gate) {
                return claimed.Add(normalizedIp);
            }
        }

        public void Clear()
        {
            lock (gate) {
                claimed.Clear();
            }
        }
    }
}
