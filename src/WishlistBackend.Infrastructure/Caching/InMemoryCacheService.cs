using Microsoft.Extensions.Caching.Memory;
using WishlistBackend.Application.Caching;
using WishlistBackend.Domain.Abstractions;

namespace WishlistBackend.Infrastructure.Caching;

/// <summary>
/// Single-instance cache-aside over a size-limited <see cref="IMemoryCache"/>.
/// A monotonically increasing generation is embedded in keys; bumping it makes
/// all prior entries unreachable. On restart the cache is empty (cold reads).
/// </summary>
public sealed class InMemoryCacheService : ICacheService
{
    private long _version;

    private readonly IMemoryCache _cache;
    private readonly CacheOptions _options;

    public InMemoryCacheService(IMemoryCache cache, CacheOptions options)
    {
        _cache = cache;
        _options = options;
    }

    public Task<long> GetVersionAsync(CancellationToken ct = default) =>
        Task.FromResult(Interlocked.Read(ref _version));

    public Task BumpVersionAsync(CancellationToken ct = default)
    {
        Interlocked.Increment(ref _version);
        return Task.CompletedTask;
    }

    public Task<(bool Hit, T? Value)> TryGetAsync<T>(string key, CancellationToken ct = default)
        where T : class
    {
        if (_cache.TryGetValue<T>(key, out var value) && value is not null)
        {
            return Task.FromResult<(bool Hit, T? Value)>((true, value));
        }

        return Task.FromResult<(bool Hit, T? Value)>((false, null));
    }

    public Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken ct = default)
        where T : class
    {
        _cache.Set(key, value, new MemoryCacheEntryOptions
        {
            Size = 1,
            AbsoluteExpirationRelativeToNow = ttl,
        });

        return Task.CompletedTask;
    }
}