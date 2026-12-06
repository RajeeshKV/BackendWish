namespace WishlistBackend.Application.Products;

/// <summary>Public/admin representation of a product.</summary>
public sealed record ProductDto(
    Guid Id,
    string ImageUrl,
    string Name,
    string Url,
    string Code,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);

/// <summary>Payload to create or update a product.</summary>
public sealed record ProductInput(
    string ImageUrl,
    string Name,
    string Url,
    string Code);

/// <summary>Paged product query parameters.</summary>
public sealed record ProductQuery(int Page, int Size, string? Code);