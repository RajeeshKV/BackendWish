using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WishlistBackend.Infrastructure.Persistence;

namespace WishlistBackend.Infrastructure.Health;

/// <summary>Result of the database health probe.</summary>
public sealed record HealthResult(string Status, string Database, DateTimeOffset CheckedAt, string? Error);

/// <summary>
/// Cached database health probe. Runs the SQL query at most once per
/// <see cref="RefreshInterval"/> to avoid frequent DB load; the cached result is
/// returned in between. Safe for concurrent requests.
/// </summary>
public sealed class DatabaseHealthService : IDisposable
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromDays(7);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DatabaseHealthService> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);

    private bool _checked;
    private DateTimeOffset _lastChecked;
    private HealthResult _cached = new("unknown", "unknown", default, null);

    public DatabaseHealthService(
        IServiceScopeFactory scopeFactory,
        ILogger<DatabaseHealthService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task<HealthResult> GetAsync(CancellationToken ct = default)
    {
        if (_checked && DateTimeOffset.UtcNow - _lastChecked < RefreshInterval)
        {
            return _cached;
        }

        await _gate.WaitAsync(ct);
        try
        {
            if (_checked && DateTimeOffset.UtcNow - _lastChecked < RefreshInterval)
            {
                return _cached;
            }

            await ProbeAsync(ct);
            return _cached;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task ProbeAsync(CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            // Lightweight SQL round-trip to confirm the database is reachable.
            // EF projects a scalar column named "Value", so alias it explicitly.
            var one = await db.Database
                .SqlQueryRaw<int>("SELECT 1 AS \"Value\"")
                .FirstOrDefaultAsync(ct);

            _cached = one == 1
                ? new HealthResult("healthy", "up", now, null)
                : new HealthResult("degraded", "down", now, "SELECT 1 returned no row");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Database health probe failed.");
            _cached = new HealthResult("degraded", "down", now, ex.Message);
        }
        finally
        {
            _checked = true;
            _lastChecked = now;
        }
    }

    public void Dispose() => _gate.Dispose();
}