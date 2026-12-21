
namespace WiseClothes.Application;

/// <summary>Result of issuing an access token.</summary>
/// <param name="Token">The signed JWT.</param>
/// <param name="ExpiresAtUtc">Expiry instant (UTC).</param>
public sealed record IssuedAccessToken(string Token, DateTimeOffset ExpiresAtUtc);
