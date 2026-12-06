using System.Globalization;
using WishlistBackend.Application.Products;

namespace WishlistBackend.Api.Endpoints;

/// <summary>Public product discovery and admin product management.</summary>
public static class ProductEndpoints
{
    private const int MaxImportBatch = 500;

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

        admin.MapPost("/import", async (
            List<ProductInput>? inputs,
            IProductService service,
            ProductInputValidator validator,
            CancellationToken ct) =>
        {
            if (inputs is null || inputs.Count == 0)
            {
                return Results.BadRequest(new { message = "No products provided." });
            }

            if (inputs.Count > MaxImportBatch)
            {
                return Results.BadRequest(new { message = $"Max {MaxImportBatch} products per import." });
            }

            var errors = new Dictionary<string, string[]>();
            for (var i = 0; i < inputs.Count; i++)
            {
                var validation = await validator.ValidateAsync(inputs[i], ct);
                if (!validation.IsValid)
                {
                    errors[i.ToString(CultureInfo.InvariantCulture)] = validation.Errors.Select(e => e.ErrorMessage).ToArray();
                }
            }

            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var created = await service.ImportAsync(inputs, ct);
            return Results.Created("/api/admin/products/import", new { count = created.Count, items = created });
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