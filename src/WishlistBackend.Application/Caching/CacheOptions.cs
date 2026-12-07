namespace WishlistBackend.Application.Caching;

/// <summary>Validated cache configuration.</summary>
public sealed class CacheOptions
{
    public const string SectionName = "Cache";

    public required string Environment { get; set; }

    /// <summary>Safety-net TTL; authoritative freshness comes from version fencing.
    /// Can be long (e.g. 24h+) because writes bump the version and fence all keys.</summary>
    public TimeSpan ProductTtl { get; set; } = TimeSpan.FromHours(24);

    public int MaxPageSize { get; set; } = 100;
}