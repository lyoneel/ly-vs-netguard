using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Formats.Tar;
using System.Text;

namespace lynetguard
{
    /// <summary>
    /// Downloads GeoLite2-Country.mmdb into the default ModConfig path. A custom geoip_database
    /// skips download. The license key is never written to the log callback.
    /// </summary>
    public static class GeoIpDownloader
    {
        public const string CurrentUrl = "https://download.maxmind.com/geoip/databases/GeoLite2-Country/download?suffix=tar.gz";
        public const string LegacyUrlPrefix = "https://download.maxmind.com/app/geoip_download?edition_id=GeoLite2-Country&license_key=";
        public const string LegacyUrlSuffix = "&suffix=tar.gz";

        public static void EnsureDefaultDatabase(NetGuardConfig config, string dataPath, Action<string> log)
        {
            EnsureDefaultDatabase(config, dataPath, log, new HttpClientHandler { AllowAutoRedirect = true });
        }

        public static void EnsureDefaultDatabase(NetGuardConfig config, string dataPath, Action<string> log, HttpMessageHandler handler)
        {
            if (config == null) return;
            if (!string.IsNullOrWhiteSpace(config.geoip_database)) return;

            string dest = NetGuardConfig.DefaultDatabasePath(dataPath);
            bool exists = File.Exists(dest);
            if (exists && File.GetLastWriteTimeUtc(dest) > DateTime.UtcNow.AddDays(-7)) return;

            if (string.IsNullOrWhiteSpace(config.geoip_license_key)) {
                if (!exists) log?.Invoke("lynetguard: geoip_license_key is empty");
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(dest));

            try {
                using (var client = new HttpClient(handler, disposeHandler: false) { Timeout = TimeSpan.FromSeconds(60) }) {
                    string url = BuildUrl(config);
                    ApplyAuth(client, config);

                    if (exists && !RemoteIsNewer(client, url, dest, log)) return;

                    using (HttpResponseMessage response = client.GetAsync(url).GetAwaiter().GetResult()) {
                        if (!response.IsSuccessStatusCode) {
                            log?.Invoke("lynetguard: geoip download failed with HTTP " + (int)response.StatusCode);
                            return;
                        }

                        string tempTar = Path.Combine(Path.GetTempPath(), "lynetguard-geolite-" + Guid.NewGuid().ToString("N") + ".tar.gz");
                        string tempDb = dest + ".tmp";
                        try {
                            using (Stream input = response.Content.ReadAsStreamAsync().GetAwaiter().GetResult())
                            using (FileStream output = File.Create(tempTar)) {
                                input.CopyTo(output);
                            }

                            if (!ExtractCountryDatabase(tempTar, tempDb)) {
                                log?.Invoke("lynetguard: geoip archive did not contain GeoLite2-Country.mmdb");
                                return;
                            }

                            if (File.Exists(dest)) File.Delete(dest);
                            File.Move(tempDb, dest);
                            log?.Invoke("lynetguard: geoip database updated");
                        }
                        finally {
                            if (File.Exists(tempTar)) File.Delete(tempTar);
                            if (File.Exists(tempDb)) File.Delete(tempDb);
                        }
                    }
                }
            }
            catch (Exception ex) {
                log?.Invoke("lynetguard: geoip download failed: " + Redact(ex.Message, config.geoip_license_key));
            }
        }

        public static string BuildUrl(NetGuardConfig config)
        {
            if (!string.IsNullOrWhiteSpace(config.geoip_account_id)) return CurrentUrl;
            return LegacyUrlPrefix + Uri.EscapeDataString(config.geoip_license_key) + LegacyUrlSuffix;
        }

        static void ApplyAuth(HttpClient client, NetGuardConfig config)
        {
            if (string.IsNullOrWhiteSpace(config.geoip_account_id)) return;

            string token = Convert.ToBase64String(Encoding.ASCII.GetBytes(config.geoip_account_id + ":" + config.geoip_license_key));
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", token);
        }

        static bool RemoteIsNewer(HttpClient client, string url, string dest, Action<string> log)
        {
            try {
                using (var request = new HttpRequestMessage(HttpMethod.Head, url))
                using (HttpResponseMessage response = client.SendAsync(request).GetAwaiter().GetResult()) {
                    if (response.StatusCode == (HttpStatusCode)429) {
                        log?.Invoke("lynetguard: geoip download failed with HTTP 429");
                        return false;
                    }

                    if (!response.IsSuccessStatusCode) return true;

                    DateTimeOffset? remote = response.Content.Headers.LastModified ?? response.Headers.Date;
                    if (remote == null) return true;
                    return remote.Value.UtcDateTime > File.GetLastWriteTimeUtc(dest);
                }
            }
            catch (Exception) {
                return true;
            }
        }

        static bool ExtractCountryDatabase(string tarGzPath, string destPath)
        {
            using (FileStream file = File.OpenRead(tarGzPath))
            using (var gzip = new GZipStream(file, CompressionMode.Decompress))
            using (var tar = new TarReader(gzip)) {
                TarEntry entry;
                while ((entry = tar.GetNextEntry()) != null) {
                    if (entry.DataStream == null) continue;
                    string name = Path.GetFileName(entry.Name.Replace('\\', '/'));
                    if (!string.Equals(name, "GeoLite2-Country.mmdb", StringComparison.Ordinal)) continue;

                    using (FileStream output = File.Create(destPath)) {
                        entry.DataStream.CopyTo(output);
                    }

                    return true;
                }
            }

            return false;
        }

        static string Redact(string message, string secret)
        {
            if (string.IsNullOrEmpty(message) || string.IsNullOrEmpty(secret)) return message;
            return message.Replace(secret, "***");
        }
    }
}
