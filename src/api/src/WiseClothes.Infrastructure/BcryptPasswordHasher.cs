using WiseClothes.Application;

namespace WiseClothes.Infrastructure;

/// <summary>BCrypt password hashing (cost 12).</summary>
public sealed class BcryptPasswordHasher : IPasswordHasher
{
    /// <summary>Hashes a password with BCrypt.</summary>
    /// <param name="password">Plaintext password.</param>
    /// <returns>The BCrypt hash.</returns>
    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, 12);

    /// <summary>Verifies a password against a BCrypt hash.</summary>
    /// <param name="password">Plaintext password.</param>
    /// <param name="hash">Stored hash.</param>
    /// <returns>True when it matches.</returns>
    public bool Verify(string password, string hash)
    {
        try
        {
            return BCrypt.Net.BCrypt.Verify(password, hash);
        }
        catch (Exception)
        {
            return false;
        }
    }
}
