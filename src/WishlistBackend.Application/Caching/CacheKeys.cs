namespace WishlistBackend.Application.Caching;

/// <summary>Canonical cache key segments and construction.</summary>
public static class CacheKeys
{
    public const string Namespace = "wishlist";
    public const string VersionKeySuffix = "product:version";

    public static string VersionKey(string environment) =>
        $"{Namespace}:{environment}:{VersionKeySuffix}";

    public static string ProductPage(string environment, long version, int page, int size) =>
        $"{Namespace}:{environment}:product:v{version}:list:{page}:{size}";

    public static string ProductSearch(
        string environment,
        long version,
        string codeHash,
        int page,
        int size) =>
        $"{Namespace}:{environment}:product:v{version}:search:{codeHash}:page:{page}:{size}";

    public static string ProductById(string environment, long version, Guid id) =>
        $"{Namespace}:{environment}:product:v{version}:id:{id}";
}