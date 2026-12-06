using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WishlistBackend.Domain.Abstractions;
using WishlistBackend.Infrastructure.Persistence;

namespace WishlistBackend.Infrastructure.Caching;

/// <summary>
/// Reliability net for cache invalidation: periodically delivers any invalidations
/// that were committed but not yet applied (e.g. after a crash), bumping the cache
/// generation so stale entries become unreachable across all replicas.
/// </summary>
public sealed class OutboxRelayService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(15);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxRelayService> _logger;

    public OutboxRelayService(IServiceScopeFactory scopeFactory, ILogger<OutboxRelayService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DeliverPendingAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Outbox relay pass failed; will retry.");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task DeliverPendingAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var cache = scope.ServiceProvider.GetRequiredService<ICacheService>();

        var pending = await db.InvalidationOutbox
            .Where(o => o.DispatchedAt == null)
            .OrderBy(o => o.CreatedAt)
            .Take(100)
            .ToListAsync(ct);

        if (pending.Count == 0)
        {
            return;
        }

        await cache.BumpVersionAsync(ct);
        var now = DateTimeOffset.UtcNow;
        foreach (var entry in pending)
        {
            entry.DispatchedAt = now;
        }

        await db.SaveChangesAsync(ct);
        _logger.LogInformation("Delivered {Count} pending cache invalidations.", pending.Count);
    }
}