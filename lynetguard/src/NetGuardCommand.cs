using System;
using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace lynetguard
{
    public static class NetGuardCommand
    {
        public const string NeedsRights =
            "lynetguard: that one needs the server's control rights. /netguard status is open to everyone, the rest is for whoever runs the server.";

        public static bool RequiresControl(string word)
        {
            switch (word) {
            case "list":
            case "deny":
            case "allow":
            case "unban":
                return true;
            default:
                return false;
            }
        }

        static bool IsOperator(TextCommandCallingArgs args)
        {
            if (args.Caller == null || args.Caller.Player == null) return true;
            return args.Caller.HasPrivilege(Privilege.controlserver);
        }

        public static TextCommandResult Handle(
            NetGuardConfig config,
            BlacklistStore blacklist,
            GeoIpLookup geoip,
            string dataPath,
            TextCommandCallingArgs args)
        {
            string word = args.RawArgs != null && args.RawArgs.Length > 0 ? args.RawArgs[0].ToLowerInvariant() : "";
            string second = args.RawArgs != null && args.RawArgs.Length > 1 ? args.RawArgs[1] : "";

            if (RequiresControl(word) && !IsOperator(args)) {
                return TextCommandResult.Success(NeedsRights);
            }

            switch (word) {
            case "":
            case "status":
                return TextCommandResult.Success(Status(config, blacklist, geoip, dataPath));
            case "list":
                return TextCommandResult.Success(List(config, blacklist));
            case "deny":
                return TextCommandResult.Success(AddCidr(config, dataPath, second, deny: true));
            case "allow":
                return TextCommandResult.Success(AddCidr(config, dataPath, second, deny: false));
            case "unban":
                return TextCommandResult.Success(Unban(blacklist, second));
            default:
                return TextCommandResult.Success("lynetguard: usage: /netguard status | list | deny <cidr> | allow <cidr> | unban <ip>");
            }
        }

        static string Status(NetGuardConfig config, BlacklistStore blacklist, GeoIpLookup geoip, string dataPath)
        {
            string db = config.ResolveDatabasePath(dataPath);
            bool loaded = geoip != null && geoip.Loaded;
            return "lynetguard: mode " + config.mode
                + ", allow_cidrs " + config.AllowCidrs.Count
                + ", deny_cidrs " + config.DenyCidrs.Count
                + ", allow_countries " + config.AllowCountries.Count
                + ", deny_countries " + config.DenyCountries.Count
                + ", blacklist " + blacklist.Count
                + ", database " + db
                + ", database_loaded " + (loaded ? "yes" : "no")
                + ", announce_blocks " + (config.announce_blocks ? "true" : "false");
        }

        static string List(NetGuardConfig config, BlacklistStore blacklist)
        {
            var text = new StringBuilder();
            text.Append("lynetguard: deny_cidrs ");
            text.Append(config.deny_cidrs.Count == 0 ? "(none)" : string.Join(", ", config.deny_cidrs));
            text.Append("; allow_cidrs ");
            text.Append(config.allow_cidrs.Count == 0 ? "(none)" : string.Join(", ", config.allow_cidrs));
            text.Append("; blacklist ");
            var rows = blacklist.Snapshot();
            if (rows.Count == 0) {
                text.Append("(none)");
            }
            else {
                for (int i = 0; i < rows.Count; i++) {
                    if (i > 0) text.Append(", ");
                    text.Append(rows[i].ip);
                }
            }

            return text.ToString();
        }

        static string AddCidr(NetGuardConfig config, string dataPath, string cidr, bool deny)
        {
            if (string.IsNullOrWhiteSpace(cidr)) {
                return deny
                    ? "lynetguard: usage: /netguard deny <cidr>"
                    : "lynetguard: usage: /netguard allow <cidr>";
            }

            if (!CidrSet.TryParse(cidr, out _)) {
                return "lynetguard: invalid cidr " + cidr;
            }

            var list = deny ? config.deny_cidrs : config.allow_cidrs;
            if (!list.Contains(cidr)) list.Add(cidr);
            config.Clamp(null);
            config.Save(dataPath);
            return "lynetguard: " + (deny ? "deny" : "allow") + " added " + cidr;
        }

        static string Unban(BlacklistStore blacklist, string ip)
        {
            if (string.IsNullOrWhiteSpace(ip)) return "lynetguard: usage: /netguard unban <ip>";

            string normalized = IpAddressKey.Normalize(ip);
            if (blacklist.Remove(normalized)) return "lynetguard: unbanned " + normalized;
            return "lynetguard: " + normalized + " is not on the blacklist";
        }
    }
}
