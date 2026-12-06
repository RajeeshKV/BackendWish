namespace WishlistBackend.Api;

/// <summary>CORS configuration. Origins are a comma-separated list.</summary>
public sealed class CorsOptions
{
    public const string SectionName = "Cors";
    public const string PolicyName = "Frontend";

    /// <summary>e.g. "https://app.example.com,http://localhost:5173".</summary>
    public string AllowedOrigins { get; set; } = string.Empty;
}