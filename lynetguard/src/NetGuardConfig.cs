using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace lynetguard
{
    /// <summary>
    /// Operator config at ModConfig/lynetguard.json. Missing files are seeded with defaults.
    /// Every list is clamped on load: invalid CIDRs are skipped, country codes stored uppercase.
    /// </summary>
    public sealed class NetGuardConfig
    {
        static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = null,
            DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        };

        [JsonPropertyName("mode")]
        public string mode { get; set; } = "allow";

        [JsonPropertyName("allow_cidrs")]
        public List<string> allow_cidrs { get; set; } = new List<string>();

        [JsonPropertyName("deny_cidrs")]
        public List<string> deny_cidrs { get; set; } = new List<string>();

        [JsonPropertyName("allow_countries")]
        public List<string> allow_countries { get; set; } = new List<string>();

        [JsonPropertyName("deny_countries")]
        public List<string> deny_countries { get; set; } = new List<string>();

        [JsonPropertyName("geoip_database")]
        public string geoip_database { get; set; } = "";

        [JsonPropertyName("geoip_account_id")]
        public string geoip_account_id { get; set; } = "";

        [JsonPropertyName("geoip_license_key")]
        public string geoip_license_key { get; set; } = "";

        [JsonPropertyName("auto_blacklist")]
        public bool auto_blacklist { get; set; } = true;

        [JsonPropertyName("exempt_loopback")]
        public bool exempt_loopback { get; set; } = true;

        [JsonPropertyName("exempt_lan")]
        public bool exempt_lan { get; set; } = true;

        [JsonPropertyName("announce_blocks")]
        public bool announce_blocks { get; set; } = false;

        public CidrSet AllowCidrs { get; private set; } = new CidrSet();
        public CidrSet DenyCidrs { get; private set; } = new CidrSet();
        public HashSet<string> AllowCountries { get; private set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> DenyCountries { get; private set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static string ConfigPath(string dataPath) => Path.Combine(dataPath, "ModConfig", "lynetguard.json");

        public static string DefaultDatabasePath(string dataPath) =>
            Path.Combine(dataPath, "ModConfig", "lynetguard", "GeoLite2-Country.mmdb");

        public string ResolveDatabasePath(string dataPath)
        {
            if (!string.IsNullOrWhiteSpace(geoip_database)) return geoip_database.Trim();
            return DefaultDatabasePath(dataPath);
        }

        public static NetGuardConfig LoadOrSeed(string dataPath, Action<string> log)
        {
            string path = ConfigPath(dataPath);
            Directory.CreateDirectory(Path.GetDirectoryName(path));

            NetGuardConfig config;
            if (!File.Exists(path)) {
                config = new NetGuardConfig();
                config.Clamp(log);
                File.WriteAllText(path, JsonSerializer.Serialize(config, JsonOptions) + Environment.NewLine);
                return config;
            }

            try {
                config = JsonSerializer.Deserialize<NetGuardConfig>(File.ReadAllText(path), JsonOptions) ?? new NetGuardConfig();
            }
            catch (Exception ex) {
                log?.Invoke("lynetguard: could not read lynetguard.json, using defaults: " + ex.Message);
                config = new NetGuardConfig();
            }

            config.Clamp(log);
            return config;
        }

        public void Save(string dataPath)
        {
            string path = ConfigPath(dataPath);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonSerializer.Serialize(this, JsonOptions) + Environment.NewLine);
        }

        public void Clamp(Action<string> log)
        {
            if (allow_cidrs == null) allow_cidrs = new List<string>();
            if (deny_cidrs == null) deny_cidrs = new List<string>();
            if (allow_countries == null) allow_countries = new List<string>();
            if (deny_countries == null) deny_countries = new List<string>();
            if (geoip_database == null) geoip_database = "";
            if (geoip_account_id == null) geoip_account_id = "";
            if (geoip_license_key == null) geoip_license_key = "";

            if (!string.Equals(mode, "allow", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(mode, "deny", StringComparison.OrdinalIgnoreCase)) {
                log?.Invoke("lynetguard: unknown mode, falling back to allow");
                mode = "allow";
            }
            else {
                mode = mode.ToLowerInvariant();
            }

            AllowCidrs = ParseCidrs(allow_cidrs, "allow_cidrs", log);
            DenyCidrs = ParseCidrs(deny_cidrs, "deny_cidrs", log);
            AllowCountries = ParseCountries(allow_countries);
            DenyCountries = ParseCountries(deny_countries);
            allow_countries = new List<string>(AllowCountries);
            deny_countries = new List<string>(DenyCountries);
        }

        static CidrSet ParseCidrs(List<string> source, string key, Action<string> log)
        {
            var set = new CidrSet();
            foreach (string raw in source) {
                if (CidrSet.TryParse(raw, out CidrRange range)) {
                    set.Add(range);
                }
                else if (!string.IsNullOrWhiteSpace(raw)) {
                    log?.Invoke("lynetguard: skipped invalid " + key + " entry " + raw);
                }
            }

            return set;
        }

        static HashSet<string> ParseCountries(List<string> source)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string raw in source) {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                set.Add(raw.Trim().ToUpperInvariant());
            }

            return set;
        }
    }
}
