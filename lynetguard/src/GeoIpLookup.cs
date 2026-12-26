using System;
using System.IO;
using System.Net;
using MaxMind.GeoIP2;
using MaxMind.GeoIP2.Exceptions;

namespace lynetguard
{
    /// <summary>
    /// MaxMind Country lookup. A missing or unreadable file makes Lookup return null.
    /// </summary>
    public sealed class GeoIpLookup : ICountryLookup, IDisposable
    {
        readonly DatabaseReader reader;

        public bool Loaded => reader != null;
        public string DatabasePath { get; }

        public GeoIpLookup(string databasePath)
        {
            DatabasePath = databasePath ?? "";
            if (string.IsNullOrWhiteSpace(databasePath) || !File.Exists(databasePath)) return;

            try {
                reader = new DatabaseReader(databasePath);
            }
            catch (Exception) {
                reader = null;
            }
        }

        public string Lookup(string normalizedAddress)
        {
            if (reader == null || string.IsNullOrWhiteSpace(normalizedAddress)) return null;
            if (!IPAddress.TryParse(normalizedAddress, out IPAddress address)) return null;

            try {
                string code = reader.Country(address).Country.IsoCode;
                return string.IsNullOrWhiteSpace(code) ? null : code;
            }
            catch (AddressNotFoundException) {
                return null;
            }
            catch (GeoIP2Exception) {
                return null;
            }
            catch (Exception) {
                return null;
            }
        }

        public void Dispose()
        {
            reader?.Dispose();
        }
    }
}
