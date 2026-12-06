using WishlistBackend.Domain.Abstractions;
using WishlistBackend.Domain.Entities;
using WishlistBackend.Domain.Enums;

namespace WishlistBackend.Infrastructure.Persistence;

/// <summary>
/// Commits the DbContext and, in the same transaction, records a cache
/// invalidation for reliable post-commit delivery.
/// </summary>
public sealed class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;

    public UnitOfWork(AppDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task EnqueueInvalidationAsync(
        InvalidationType type,
        string payload,
        CancellationToken ct = default)
    {
        await _db.InvalidationOutbox.AddAsync(new InvalidationOutbox
        {
            Type = type,
            Payload = payload,
            CreatedAt = _clock.UtcNow,
        }, ct);
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);
}