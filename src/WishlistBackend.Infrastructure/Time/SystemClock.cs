using WishlistBackend.Domain.Abstractions;

namespace WishlistBackend.Infrastructure.Time;

/// <summary>System clock.</summary>
public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}