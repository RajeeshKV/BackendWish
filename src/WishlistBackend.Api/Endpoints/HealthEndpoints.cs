using WishlistBackend.Infrastructure.Health;

namespace WishlistBackend.Api.Endpoints;

/// <summary>Liveness/keep-alive endpoint with cached weekly DB probe.</summary>
public static class HealthEndpoints
{
    public static void MapHealthEndpoints(this WebApplication app)
    {
        app.MapMethods("/health", new[] { "GET", "OPTIONS" }, async (
            HttpContext context,
            DatabaseHealthService health,
            CancellationToken ct) =>
        {
            if (HttpMethods.IsOptions(context.Request.Method))
            {
                return Results.NoContent();
            }

            var result = await health.GetAsync(ct);
            return Results.Ok(result);
        });
    }
}