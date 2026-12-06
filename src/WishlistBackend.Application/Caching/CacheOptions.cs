namespace WishlistBackend.Application.Caching;

/// <summary>Validated cache configuration.</summary>
public sealed class CacheOptions
{
    public const string SectionName = "Cache";

    public required string Environment { get; set; }

    /// <summary>Safety-net TTL; authoritative freshness comes from version fencing.</summary>
    public TimeSpan ProductTtl { get; set; } = TimeSpan.FromMinutes(5);

    public int MaxPageSize { get; set; } = 100;
}