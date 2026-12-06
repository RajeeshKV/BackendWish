using WishlistBackend.Domain.Entities;

namespace WishlistBackend.Domain.Abstractions;

/// <summary>Persistence port for products. Reads return projected data; writes are tracked.</summary>
public interface IProductRepository
{
    Task<Product?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task<(IReadOnlyList<Product> Items, int Total)> GetPageAsync(
        int page,
        int size,
        string? code,
        CancellationToken ct = default);

    Task AddAsync(Product product, CancellationToken ct = default);

    void Update(Product product);

    void Remove(Product product);
}