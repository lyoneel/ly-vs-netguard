using System;
using Vintagestory.API.Server;
using Vintagestory.Server;

namespace lynetguard
{
    /// <summary>
    /// Static bridge used by the Harmony patches. Until Load runs, ShouldRefuse admits and
    /// RecordBadPacket records nothing.
    /// </summary>
    public static class NetGuardRuntime
    {
        static readonly object gate = new object();
        static NetGuardPolicy policy;
        static BlacklistStore blacklist;
        static BlockAnnounce announce;
        static NetGuardConfig config;
        static Action<string> log;
        static Action<string> broadcast;

        public static void Load(
            NetGuardConfig loadedConfig,
            NetGuardPolicy loadedPolicy,
            BlacklistStore loadedBlacklist,
            BlockAnnounce loadedAnnounce,
            Action<string> logger,
            Action<string> broadcastCallback)
        {
            lock (gate) {
                config = loadedConfig;
                policy = loadedPolicy;
                blacklist = loadedBlacklist;
                announce = loadedAnnounce ?? new BlockAnnounce();
                log = logger;
                broadcast = broadcastCallback;
            }
        }

        public static bool ShouldRefuseAtAccept(string address)
        {
            return Refuse(address, acceptOnly: true);
        }

        public static bool ShouldRefuse(string address)
        {
            return Refuse(address, acceptOnly: false);
        }

        public static bool IsWhitelisted(object server, string playerName, string playerUid, bool localConnection)
        {
            var main = server as Vintagestory.Server.ServerMain;
            if (main == null || main.PlayerDataManager == null || main.Config == null) return false;

            bool whitelistOn = main.Config.WhitelistMode == EnumWhitelistMode.On
                || (main.Config.WhitelistMode == EnumWhitelistMode.Default && main.IsDedicatedServer);
            if (!whitelistOn || localConnection) return false;

            PlayerEntry entry = main.PlayerDataManager.GetPlayerWhitelist(playerName, playerUid);
            if (entry == null) return false;
            return WhitelistPass.IsCurrent(entry.UntilDate, DateTime.Now);
        }

        static bool Refuse(string address, bool acceptOnly)
        {
            NetGuardPolicy current;
            NetGuardConfig currentConfig;
            BlockAnnounce currentAnnounce;
            Action<string> currentBroadcast;
            Action<string> currentLog;

            lock (gate) {
                current = policy;
                currentConfig = config;
                currentAnnounce = announce;
                currentBroadcast = broadcast;
                currentLog = log;
            }

            if (current == null) return false;
            bool refuse = acceptOnly ? current.ShouldRefuseAtAccept(address) : current.ShouldRefuse(address);
            if (!refuse) return false;

            if (currentConfig != null && currentConfig.announce_blocks && currentAnnounce != null) {
                string ip = IpAddressKey.Normalize(address);
                if (currentAnnounce.TryClaim(ip)) {
                    string line = BlockAnnounce.Format(ip, current.CountryOf(ip));
                    currentLog?.Invoke(line);
                    currentBroadcast?.Invoke(line);
                }
            }

            return true;
        }

        public static void RecordBadPacket(string address, string msg)
        {
            NetGuardConfig currentConfig;
            NetGuardPolicy currentPolicy;
            BlacklistStore currentBlacklist;
            Action<string> currentLog;

            lock (gate) {
                currentConfig = config;
                currentPolicy = policy;
                currentBlacklist = blacklist;
                currentLog = log;
            }

            if (currentConfig == null || currentBlacklist == null || currentPolicy == null) return;
            if (!currentConfig.auto_blacklist) return;
            if (currentPolicy.IsExempt(address)) return;

            string ip = IpAddressKey.Normalize(address);
            if (string.IsNullOrEmpty(ip)) return;

            bool added = currentBlacklist.Add(ip, msg ?? "bad packet");
            currentLog?.Invoke(added
                ? "lynetguard: blacklisted " + ip
                : "lynetguard: blacklist refreshed " + ip);
        }

        public static void LogRefuse(string address)
        {
            Action<string> currentLog;
            lock (gate) currentLog = log;
            currentLog?.Invoke("lynetguard: refused " + IpAddressKey.Normalize(address));
        }

        public static void Clear()
        {
            lock (gate) {
                announce?.Clear();
                policy = null;
                blacklist = null;
                announce = null;
                config = null;
                log = null;
                broadcast = null;
            }
        }
    }
}
