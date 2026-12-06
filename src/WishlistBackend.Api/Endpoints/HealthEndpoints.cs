using WishlistBackend.Infrastructure.Health;

namespace WishlistBackend.Api.Endpoints;

/// <summary>Liveness/keep-alive endpoint with cached weekly DB probe.</summary>
public static class HealthEndpoints
{
    public static void MapHealthEndpoints(this WebApplication app)
    {
        app.MapMethods("/health", new[] { "GET", "HEAD" }, async (
            HttpContext context,
            DatabaseHealthService health,
            CancellationToken ct) =>
        {
            var result = await health.GetAsync(ct);

            // HEAD mirrors GET's status but returns no body.
            if (HttpMethods.IsHead(context.Request.Method))
            {
                return Results.Ok();
            }

            return Results.Ok(result);
        });
    }
}