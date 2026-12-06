namespace WishlistBackend.Domain.Entities;

/// <summary>Administrator account authenticating with username + password.</summary>
public sealed class AdminUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public int FailedAccessAttempts { get; set; }
    public DateTimeOffset? LockoutUntil { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public bool IsLockedOut(DateTimeOffset now) => LockoutUntil is { } until && until > now;

    public void RegisterFailure(int maxAttempts, DateTimeOffset now)
    {
        FailedAccessAttempts++;
        if (FailedAccessAttempts >= maxAttempts)
        {
            LockoutUntil = now.AddMinutes(15);
        }

        UpdatedAt = now;
    }

    public void RegisterSuccess()
    {
        FailedAccessAttempts = 0;
        LockoutUntil = null;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}