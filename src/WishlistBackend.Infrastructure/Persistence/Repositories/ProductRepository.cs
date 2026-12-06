using Microsoft.EntityFrameworkCore;
using WishlistBackend.Domain.Abstractions;
using WishlistBackend.Domain.Entities;

namespace WishlistBackend.Infrastructure.Persistence.Repositories;

/// <summary>EF Core product repository. Reads are no-tracking and projected by callers.</summary>
public sealed class ProductRepository : IProductRepository
{
    private readonly AppDbContext _db;

    public ProductRepository(AppDbContext db) => _db = db;

    public Task<Product?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        _db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<(IReadOnlyList<Product> Items, int Total)> GetPageAsync(
        int page,
        int size,
        string? code,
        CancellationToken ct = default)
    {
        var query = _db.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(code))
        {
            var normalized = code.Trim();
            query = query
                .Where(p => p.Code == normalized || EF.Functions.ILike(p.Code, $"%{normalized}%"))
                .OrderBy(p => p.Code == normalized ? 0 : 1)
                .ThenByDescending(p => p.CreatedAt);
        }
        else
        {
            query = query.OrderByDescending(p => p.CreatedAt);
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task AddAsync(Product product, CancellationToken ct = default) =>
        await _db.Products.AddAsync(product, ct);

    public void Update(Product product) => _db.Products.Update(product);

    public void Remove(Product product) => _db.Products.Remove(product);
}