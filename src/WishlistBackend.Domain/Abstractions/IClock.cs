namespace WishlistBackend.Domain.Abstractions;

/// <summary>Timestamps for a single request.</summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}