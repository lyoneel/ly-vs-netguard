using System;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace lynetguard
{
    public class NetGuardSystem : ModSystem
    {
        Harmony harmony;
        ICoreServerAPI api;
        NetGuardConfig config;
        BlacklistStore blacklist;
        GeoIpLookup geoip;
        BlockAnnounce announce;
        string dataPath;

        public override bool ShouldLoad(EnumAppSide forSide) => forSide == EnumAppSide.Server;

        public override void Start(ICoreAPI api)
        {
            harmony = new Harmony("lynetguard");
            try {
                harmony.PatchAll(typeof(NetGuardSystem).Assembly);
                Mod.Logger.Notification("lynetguard: Harmony patches attached on game version " + GameVersion.OverallVersion);
            }
            catch (Exception ex) {
                Mod.Logger.Error("lynetguard: Harmony attach failed, vanilla accept stays in force: " + ex.Message);
            }
        }

        public override void StartServerSide(ICoreServerAPI serverApi)
        {
            api = serverApi;
            dataPath = GamePaths.DataPath;
            Action<string> log = line => api.Logger.Notification(line);

            config = NetGuardConfig.LoadOrSeed(dataPath, log);
            GeoIpDownloader.EnsureDefaultDatabase(config, dataPath, log);
            geoip = new GeoIpLookup(config.ResolveDatabasePath(dataPath));
            blacklist = new BlacklistStore(dataPath);
            blacklist.Load();
            announce = new BlockAnnounce();

            var policy = new NetGuardPolicy(config, blacklist, geoip);
            NetGuardRuntime.Load(
                config,
                policy,
                blacklist,
                announce,
                log,
                line => api.Event.EnqueueMainThreadTask(
                    () => api.BroadcastMessageToAllGroups(line, EnumChatType.AllGroups),
                    "lynetguard"));

            api.ChatCommands.GetOrCreate("netguard")
                .WithDescription("Net guard: status, list, deny, allow, unban.")
                .IgnoreAdditionalArgs()
                .RequiresPrivilege(Privilege.chat)
                .HandleWith(args => NetGuardCommand.Handle(config, blacklist, geoip, dataPath, args));

            api.Logger.Notification(
                "lynetguard: starting on game version " + GameVersion.OverallVersion
                + ", mode " + config.mode
                + ", announce_blocks " + (config.announce_blocks ? "true" : "false")
                + ", database " + config.ResolveDatabasePath(dataPath)
                + ", database_loaded " + (geoip.Loaded ? "yes" : "no"));
        }

        public override void Dispose()
        {
            harmony?.UnpatchAll("lynetguard");
            harmony = null;
            geoip?.Dispose();
            geoip = null;
            NetGuardRuntime.Clear();
        }
    }
}
