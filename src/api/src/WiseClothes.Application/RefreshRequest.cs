
namespace WiseClothes.Application;

/// <summary>Refresh-token rotation request.</summary>
/// <param name="RefreshToken">Current refresh token plaintext.</param>
public sealed record RefreshRequest(string RefreshToken);
