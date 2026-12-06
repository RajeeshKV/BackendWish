namespace WishlistBackend.Application.Auth;

/// <summary>Validated authentication configuration.</summary>
public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    public int MaxFailedAttempts { get; set; } = 5;
    public TimeSpan OtpLifetime { get; set; } = TimeSpan.FromMinutes(10);
    public int OtpMaxAttempts { get; set; } = 5;
    public TimeSpan RefreshTokenLifetime { get; set; } = TimeSpan.FromDays(7);
}