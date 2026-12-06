namespace WishlistBackend.Domain.Abstractions;

/// <summary>
/// Cache-aside port with generation fencing. A monotonically increasing
/// <c>version</c> is embedded in keys; bumping it makes all prior entries
/// unreachable without enumerating them.
/// </summary>
public interface ICacheService
{
    Task<long> GetVersionAsync(CancellationToken ct = default);

    Task BumpVersionAsync(CancellationToken ct = default);

    Task<(bool Hit, T? Value)> TryGetAsync<T>(string key, CancellationToken ct = default)
        where T : class;

    Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken ct = default)
        where T : class;
}