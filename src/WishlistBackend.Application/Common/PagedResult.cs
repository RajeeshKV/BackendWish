namespace WishlistBackend.Application.Common;

/// <summary>A single page of results plus the total count for pagination.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int Size, int Total)
{
    public int TotalPages => Size <= 0 ? 0 : (int)Math.Ceiling(Total / (double)Size);
}