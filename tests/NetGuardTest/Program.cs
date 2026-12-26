using System;
using System.Collections.Generic;
using System.IO;
using lynetguard;

namespace lynetguard.tests
{
    public static class Program
    {
        static int checks;
        static int failures;

        static void Check(bool condition, string label)
        {
            checks++;
            if (condition) {
                Console.WriteLine("ok   " + label);
                return;
            }

            failures++;
            Console.WriteLine("FAIL " + label);
        }

        public static int Main()
        {
            Check(IpAddressKey.Normalize("::ffff:154.16.44.203") == "154.16.44.203", "mapped ipv6 normalize");

            var cidrs = new CidrSet();
            CidrSet.TryParse("154.16.44.0/24", out CidrRange range);
            cidrs.Add(range);
            Check(cidrs.Contains("154.16.44.203"), "cidr hit");
            Check(!cidrs.Contains("154.16.45.1"), "cidr miss");

            string data = Path.Combine(Path.GetTempPath(), "lynetguard-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(data);

            var blacklist = new BlacklistStore(data);
            blacklist.Add("154.16.44.203", "invalid packet");
            var denyConfig = new NetGuardConfig { mode = "deny", exempt_loopback = true, exempt_lan = true };
            denyConfig.Clamp(null);
            var denyPolicy = new NetGuardPolicy(denyConfig, blacklist, new FakeLookup(null));
            Check(denyPolicy.ShouldRefuse("154.16.44.203"), "blacklist refuse");
            Check(denyPolicy.ShouldRefuseAtAccept("154.16.44.203"), "blacklist still refuses at accept");
            Check(!denyPolicy.ShouldRefuse("127.0.0.1"), "loopback admit");

            var allowConfig = new NetGuardConfig { mode = "allow", exempt_loopback = true, exempt_lan = true };
            allowConfig.Clamp(null);
            var allowPolicy = new NetGuardPolicy(allowConfig, new BlacklistStore(data), new FakeLookup("CN"));
            Check(!allowPolicy.ShouldRefuse("192.168.1.20"), "lan admit in allow-mode");
            Check(allowPolicy.ShouldRefuse("8.8.8.8"), "allow-mode miss refuse");
            Check(!allowPolicy.ShouldRefuseAtAccept("8.8.8.8"), "allow-mode miss waits until identification");
            Check(allowPolicy.ShouldRefuseAllowMiss("8.8.8.8"), "allow-mode miss refuses after identification");
            Check(WhitelistPass.Matches("uid-a", "Rina", "uid-a", "Other"), "whitelist matches uid");
            Check(WhitelistPass.Matches(null, "Rina", "uid-a", "rina"), "whitelist matches name when uid is missing");
            Check(!WhitelistPass.Matches("uid-a", "Rina", "uid-b", "Rina"), "whitelist uid miss");
            Check(WhitelistPass.IsCurrent(null, DateTime.UtcNow), "whitelist with no expiry stays current");
            Check(!WhitelistPass.IsCurrent(DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow), "expired whitelist entry is not current");

            var countryAllow = new NetGuardConfig { mode = "allow" };
            countryAllow.allow_countries.Add("CN");
            countryAllow.Clamp(null);
            var countryPolicy = new NetGuardPolicy(countryAllow, new BlacklistStore(data), new FakeLookup("CN"));
            Check(!countryPolicy.ShouldRefuse("154.16.44.203"), "allow-country hit");

            var nullCountry = new NetGuardPolicy(countryAllow, new BlacklistStore(data), new FakeLookup(null));
            Check(nullCountry.ShouldRefuse("154.16.44.203"), "allow-mode refuse when country lookup is null");

            blacklist.Add("154.16.44.203", "again");
            var reloaded = new BlacklistStore(data);
            reloaded.Load();
            Check(reloaded.Count == 1 && reloaded.Contains("154.16.44.203"), "blacklist persist round-trip");

            var seeded = NetGuardConfig.LoadOrSeed(data, _ => { });
            Check(seeded.ResolveDatabasePath(data) == NetGuardConfig.DefaultDatabasePath(data), "default database path");
            Check(seeded.announce_blocks == false, "announce_blocks default false");
            Check(seeded.mode == "allow", "mode default allow");

            var custom = new NetGuardConfig { geoip_database = "/tmp/custom.mmdb", geoip_license_key = "secret-key" };
            var logs = new List<string>();
            GeoIpDownloader.EnsureDefaultDatabase(custom, data, logs.Add);
            Check(!File.Exists(NetGuardConfig.DefaultDatabasePath(data)), "custom database path skips download");

            var emptyKey = new NetGuardConfig { geoip_license_key = "" };
            logs.Clear();
            GeoIpDownloader.EnsureDefaultDatabase(emptyKey, data, logs.Add);
            Check(logs.Exists(line => line.Contains("geoip_license_key is empty")), "empty license key skips download");
            Check(!logs.Exists(line => line.Contains("secret-key")), "download logs hide license key");

            var missing = new GeoIpLookup(Path.Combine(data, "missing.mmdb"));
            Check(missing.Lookup("154.16.44.203") == null, "missing geoip file lookup is null");
            missing.Dispose();

            Check(BlockAnnounce.Format("154.16.44.203", "CN") == "lynetguard: blocked 154.16.44.203 from CN", "block announce names ip and country");
            Check(BlockAnnounce.Format("154.16.44.203", null) == "lynetguard: blocked 154.16.44.203 from unknown", "block announce unknown country");

            var announce = new BlockAnnounce();
            bool first = announce.TryClaim("154.16.44.203");
            bool second = announce.TryClaim("154.16.44.203");
            bool other = announce.TryClaim("154.16.45.1");
            Check(first && !second && other, "block announce once per ip");

            var unknownModePath = Path.Combine(Path.GetTempPath(), "lynetguard-mode-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(unknownModePath, "ModConfig"));
            File.WriteAllText(NetGuardConfig.ConfigPath(unknownModePath), "{ \"mode\": \"nope\" }\n");
            var fallback = NetGuardConfig.LoadOrSeed(unknownModePath, _ => { });
            Check(fallback.mode == "allow", "unknown mode falls back to allow");

            try { Directory.Delete(data, true); } catch { }
            try { Directory.Delete(unknownModePath, true); } catch { }

            Console.WriteLine(checks + " checks, " + failures + " failed");
            return failures == 0 ? 0 : 1;
        }

        sealed class FakeLookup : ICountryLookup
        {
            readonly string code;
            public FakeLookup(string code) { this.code = code; }
            public string Lookup(string normalizedAddress) => this.code;
        }
    }
}
