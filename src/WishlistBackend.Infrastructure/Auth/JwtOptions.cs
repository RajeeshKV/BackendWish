namespace WishlistBackend.Infrastructure.Auth;

/// <summary>Validated JWT configuration.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public required string Issuer { get; set; }
    public required string Audience { get; set; }

    /// <summary>Symmetric signing key (>= 32 bytes of entropy).</summary>
    public required string SigningKey { get; set; }

    public int AccessTokenMinutes { get; set; } = 60;
}