using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WishlistBackend.Domain.Enums;
using WishlistBackend.Infrastructure.Persistence;

namespace WishlistBackend.Api;

/// <summary>
/// Applies reviewed, committed EF migrations before serving requests.
/// Modes: ApplyAndRun (default), ApplyOnly (exit after applying), Disabled.
/// Never generates migrations or uses EnsureCreated at runtime.
/// </summary>
public static class MigrationExtensions
{
    public static async Task ApplyMigrationsAsync(this WebApplication app, CancellationToken ct = default)
    {
        var mode = app.Services.GetRequiredService<IOptions<MigrationOptions>>().Value.Mode;
        var logger = app.Services.GetRequiredService<ILogger<Program>>();

        if (mode is MigrationMode.Disabled)
        {
            logger.LogInformation("Startup migrations disabled.");
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var started = DateTimeOffset.UtcNow;
        logger.LogInformation("Applying migrations (mode {Mode})...", mode);
        await db.Database.MigrateAsync(ct);
        logger.LogInformation("Migrations applied in {Elapsed}.", DateTimeOffset.UtcNow - started);

        if (mode is MigrationMode.ApplyOnly)
        {
            logger.LogInformation("ApplyOnly complete; exiting without serving.");
            Environment.Exit(0);
        }
    }
}