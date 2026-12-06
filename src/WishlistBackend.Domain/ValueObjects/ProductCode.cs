using WishlistBackend.Domain.Common;

namespace WishlistBackend.Domain.ValueObjects;

/// <summary>
/// Alphanumeric product code (e.g. "KURTI101"). Normalized to uppercase and
/// validated on creation so exact-match search is a cheap, index-friendly equality.
/// </summary>
public sealed record ProductCode
{
    public const int MaxLength = 32;

    public string Value { get; }

    private ProductCode(string value) => Value = value;

    public static ProductCode Create(string? raw)
    {
        var normalized = raw?.Trim().ToUpperInvariant() ?? string.Empty;
        if (normalized.Length is 0 or > MaxLength)
        {
            throw new DomainException($"Product code must be 1-{MaxLength} characters.");
        }

        if (!normalized.All(char.IsLetterOrDigit))
        {
            throw new DomainException("Product code must be alphanumeric.");
        }

        return new ProductCode(normalized);
    }

    public static implicit operator string(ProductCode code) => code.Value;

    public override string ToString() => Value;
}