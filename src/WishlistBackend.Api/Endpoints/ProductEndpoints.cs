using WishlistBackend.Application.Products;

namespace WishlistBackend.Api.Endpoints;

/// <summary>Public product discovery and admin product management.</summary>
public static class ProductEndpoints
{
    public static void MapProductEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/products");

        group.MapGet("/", async (
            IProductService service,
            int? page,
            int? size,
            string? code,
            CancellationToken ct) =>
        {
            var result = await service.GetPageAsync(
                new ProductQuery(page ?? 1, size ?? 20, code), ct);
            return Results.Ok(result);
        });

        var admin = app.MapGroup("/api/admin/products").RequireAuthorization();

        admin.MapGet("/", async (
            IProductService service,
            int? page,
            int? size,
            string? code,
            CancellationToken ct) =>
        {
            var result = await service.GetPageAsync(
                new ProductQuery(page ?? 1, size ?? 20, code), ct);
            return Results.Ok(result);
        });

        admin.MapPost("/", async (
            ProductInput input,
            IProductService service,
            ProductInputValidator validator,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(input, ct);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.ToDictionary());
            }

            var created = await service.CreateAsync(input, ct);
            return Results.Created($"/api/admin/products/{created.Id}", created);
        });

        admin.MapPut("/{id:guid}", async (
            Guid id,
            ProductInput input,
            IProductService service,
            ProductInputValidator validator,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(input, ct);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.ToDictionary());
            }

            try
            {
                return Results.Ok(await service.UpdateAsync(id, input, ct));
            }
            catch (Domain.Common.DomainException)
            {
                return Results.NotFound();
            }
        });

        admin.MapDelete("/{id:guid}", async (
            Guid id,
            IProductService service,
            CancellationToken ct) =>
        {
            try
            {
                await service.DeleteAsync(id, ct);
                return Results.NoContent();
            }
            catch (Domain.Common.DomainException)
            {
                return Results.NotFound();
            }
        });
    }
}