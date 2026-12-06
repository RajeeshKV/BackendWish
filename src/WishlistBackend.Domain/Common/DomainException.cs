namespace WishlistBackend.Domain.Common;

/// <summary>Thrown when a domain invariant or input contract is violated.</summary>
public sealed class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}