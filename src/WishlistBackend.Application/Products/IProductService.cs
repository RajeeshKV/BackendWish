using WishlistBackend.Application.Common;

namespace WishlistBackend.Application.Products;

/// <summary>Use-case boundary for product reads and writes.</summary>
public interface IProductService
{
    Task<PagedResult<ProductDto>> GetPageAsync(ProductQuery query, CancellationToken ct = default);

    Task<ProductDto?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task<ProductDto> CreateAsync(ProductInput input, CancellationToken ct = default);

    Task<IReadOnlyList<ProductDto>> ImportAsync(
        IReadOnlyList<ProductInput> inputs,
        CancellationToken ct = default);

    Task<ProductDto> UpdateAsync(Guid id, ProductInput input, CancellationToken ct = default);

    Task DeleteAsync(Guid id, CancellationToken ct = default);
}