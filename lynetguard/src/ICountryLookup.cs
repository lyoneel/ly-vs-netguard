namespace lynetguard
{
    /// <summary>
    /// Country lookup used by policy. Returns an ISO 3166-1 alpha-2 code, or null when the
    /// address has no country or the database cannot answer.
    /// </summary>
    public interface ICountryLookup
    {
        string Lookup(string normalizedAddress);
    }
}
