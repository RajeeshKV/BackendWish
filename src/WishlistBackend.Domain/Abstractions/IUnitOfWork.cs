using WishlistBackend.Domain.Enums;

namespace WishlistBackend.Domain.Abstractions;

/// <summary>
/// Commits the current unit of work and durably records a cache invalidation
/// in the same transaction (commit-then-invalidate; delivery is best-effort).
/// </summary>
public interface IUnitOfWork
{
    Task EnqueueInvalidationAsync(InvalidationType type, string payload, CancellationToken ct = default);

    Task<int> SaveChangesAsync(CancellationToken ct = default);
}