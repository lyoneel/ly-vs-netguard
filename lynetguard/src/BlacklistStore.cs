using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace lynetguard
{
    public sealed class BlacklistEntry
    {
        [JsonPropertyName("ip")]
        public string ip { get; set; }

        [JsonPropertyName("reason")]
        public string reason { get; set; }

        [JsonPropertyName("first_seen")]
        public string first_seen { get; set; }

        [JsonPropertyName("last_seen")]
        public string last_seen { get; set; }
    }

    /// <summary>
    /// Persistent auto-blacklist at ModConfig/lynetguard-blacklist.json. Add is idempotent on
    /// the normalized IP and refreshes last_seen.
    /// </summary>
    public sealed class BlacklistStore
    {
        static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
        };

        readonly string path;
        readonly Dictionary<string, BlacklistEntry> entries = new Dictionary<string, BlacklistEntry>(StringComparer.Ordinal);
        readonly object gate = new object();

        public BlacklistStore(string dataPath)
        {
            path = Path.Combine(dataPath, "ModConfig", "lynetguard-blacklist.json");
        }

        public int Count
        {
            get { lock (gate) return entries.Count; }
        }

        public IReadOnlyList<BlacklistEntry> Snapshot()
        {
            lock (gate) {
                return new List<BlacklistEntry>(entries.Values);
            }
        }

        public bool Contains(string normalizedIp)
        {
            lock (gate) return entries.ContainsKey(normalizedIp);
        }

        public void Load()
        {
            lock (gate) {
                entries.Clear();
                if (!File.Exists(path)) return;

                List<BlacklistEntry> loaded = JsonSerializer.Deserialize<List<BlacklistEntry>>(File.ReadAllText(path), JsonOptions);
                if (loaded == null) return;

                foreach (BlacklistEntry entry in loaded) {
                    if (entry == null || string.IsNullOrWhiteSpace(entry.ip)) continue;
                    string ip = IpAddressKey.Normalize(entry.ip);
                    entry.ip = ip;
                    entries[ip] = entry;
                }
            }
        }

        public bool Add(string normalizedIp, string reason)
        {
            string now = DateTime.UtcNow.ToString("o");
            lock (gate) {
                if (entries.TryGetValue(normalizedIp, out BlacklistEntry existing)) {
                    existing.last_seen = now;
                    if (!string.IsNullOrEmpty(reason)) existing.reason = reason;
                    SaveUnlocked();
                    return false;
                }

                entries[normalizedIp] = new BlacklistEntry
                {
                    ip = normalizedIp,
                    reason = reason ?? "",
                    first_seen = now,
                    last_seen = now,
                };
                SaveUnlocked();
                return true;
            }
        }

        public bool Remove(string normalizedIp)
        {
            lock (gate) {
                bool removed = entries.Remove(normalizedIp);
                if (removed) SaveUnlocked();
                return removed;
            }
        }

        void SaveUnlocked()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var list = new List<BlacklistEntry>(entries.Values);
            File.WriteAllText(path, JsonSerializer.Serialize(list, JsonOptions) + Environment.NewLine);
        }
    }
}
