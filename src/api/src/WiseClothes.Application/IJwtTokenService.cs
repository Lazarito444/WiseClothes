
namespace WiseClothes.Application;

/// <summary>JWT issuing port (15-minute access tokens).</summary>
public interface IJwtTokenService
{
    /// <summary>Creates a signed access token for a user.</summary>
    /// <param name="userId">User primary key (sub claim).</param>
    /// <param name="email">User email (email claim).</param>
    /// <param name="nowUtc">Issuance instant (UTC).</param>
    /// <returns>The issued token and expiry.</returns>
    IssuedAccessToken CreateAccessToken(Guid userId, string email, DateTimeOffset nowUtc);

    /// <summary>Creates a new opaque refresh token plaintext.</summary>
    /// <returns>The plaintext token (only its hash is stored).</returns>
    string CreateRefreshToken();
}
