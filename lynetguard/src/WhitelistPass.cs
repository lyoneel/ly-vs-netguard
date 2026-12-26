using System;

namespace lynetguard
{
    /// <summary>
    /// Game-free whitelist match. A current entry lets that player pass Net Guard even
    /// when the IP would otherwise be refused.
    /// </summary>
    public static class WhitelistPass
    {
        public static bool IsCurrent(DateTime? untilDate, DateTime now)
        {
            return untilDate == null || untilDate.Value >= now;
        }

        public static bool Matches(string entryUid, string entryName, string playerUid, string playerName)
        {
            if (entryUid == null || playerUid == null) {
                return string.Equals(entryName, playerName, StringComparison.OrdinalIgnoreCase);
            }

            return entryUid == playerUid;
        }
    }
}
