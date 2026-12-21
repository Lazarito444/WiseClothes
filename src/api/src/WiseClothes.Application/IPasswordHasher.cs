
namespace WiseClothes.Application;

/// <summary>Password hashing port (BCrypt in Infrastructure).</summary>
public interface IPasswordHasher
{
    /// <summary>Hashes a plaintext password.</summary>
    /// <param name="password">Plaintext password.</param>
    /// <returns>The password hash.</returns>
    string Hash(string password);

    /// <summary>Verifies a plaintext password against a hash.</summary>
    /// <param name="password">Plaintext password.</param>
    /// <param name="hash">Stored hash.</param>
    /// <returns>True when the password matches.</returns>
    bool Verify(string password, string hash);
}
