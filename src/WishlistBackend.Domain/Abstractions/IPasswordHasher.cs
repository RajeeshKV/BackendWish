namespace WishlistBackend.Domain.Abstractions;

/// <summary>One-way password hashing and verification.</summary>
public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string password, string hash);
}