using WishlistBackend.Domain.Enums;

namespace WishlistBackend.Domain.Entities;

/// <summary>
/// Durable record of a cache invalidation to be delivered after the DB commit.
/// Written in the same transaction as the mutation so it survives crashes.
/// </summary>
public sealed class InvalidationOutbox
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public InvalidationType Type { get; set; }
    public string Payload { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? DispatchedAt { get; set; }
}