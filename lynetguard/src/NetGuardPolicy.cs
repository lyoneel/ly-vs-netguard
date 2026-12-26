using System;

namespace lynetguard
{
    /// <summary>
    /// Game-free refuse decision. Harmony and the command surface call this; they do not
    /// reimplement the order.
    /// </summary>
    public sealed class NetGuardPolicy
    {
        readonly NetGuardConfig config;
        readonly BlacklistStore blacklist;
        readonly ICountryLookup lookup;

        public NetGuardPolicy(NetGuardConfig config, BlacklistStore blacklist, ICountryLookup lookup)
        {
            this.config = config;
            this.blacklist = blacklist;
            this.lookup = lookup;
        }

        public bool ShouldRefuse(string address)
        {
            if (ShouldRefuseAtAccept(address)) return true;
            return ShouldRefuseAllowMiss(address);
        }

        /// <summary>
        /// Hard blocks that can run before the game knows the player: blacklist, deny
        /// ranges, and deny countries. Allow-mode misses wait until identification so a
        /// whitelisted player can still get through.
        /// </summary>
        public bool ShouldRefuseAtAccept(string address)
        {
            string ip = IpAddressKey.Normalize(address);
            if (string.IsNullOrEmpty(ip)) return false;

            if (IsExempt(ip)) return false;

            if (blacklist != null && blacklist.Contains(ip)) return true;

            if (config.DenyCidrs.Contains(ip)) return true;

            string country = CountryOf(ip);
            if (country != null && config.DenyCountries.Contains(country)) return true;

            return false;
        }

        /// <summary>
        /// Allow-mode and allow-country misses. These run at identification, after the
        /// player name and uid are known.
        /// </summary>
        public bool ShouldRefuseAllowMiss(string address)
        {
            string ip = IpAddressKey.Normalize(address);
            if (string.IsNullOrEmpty(ip)) return false;
            if (IsExempt(ip)) return false;

            string country = CountryOf(ip);

            if (string.Equals(config.mode, "allow", StringComparison.OrdinalIgnoreCase)) {
                bool cidrHit = config.AllowCidrs.Contains(ip);
                bool countryHit = country != null && config.AllowCountries.Contains(country);
                if (!cidrHit && !countryHit) return true;
            }

            if (config.AllowCountries.Count > 0 && (country == null || !config.AllowCountries.Contains(country))) {
                return true;
            }

            return false;
        }

        public string CountryOf(string normalizedAddress)
        {
            if (!NeedsLookup()) return null;
            return lookup?.Lookup(normalizedAddress);
        }

        public bool NeedsLookup()
        {
            return config.AllowCountries.Count > 0
                || config.DenyCountries.Count > 0
                || config.announce_blocks;
        }

        public bool IsExempt(string address)
        {
            string ip = IpAddressKey.Normalize(address);
            if (config.exempt_loopback && IpAddressKey.IsLoopback(ip)) return true;
            if (config.exempt_lan && IpAddressKey.IsLan(ip)) return true;
            return false;
        }
    }
}
