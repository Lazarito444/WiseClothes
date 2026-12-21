namespace WiseClothes.IntegrationTests;

/// <summary>Token pair returned by auth endpoints (test helper).</summary>
/// <param name="AccessToken">Access token.</param>
/// <param name="RefreshToken">Refresh token.</param>
internal sealed record AuthTokens(string AccessToken, string RefreshToken);
