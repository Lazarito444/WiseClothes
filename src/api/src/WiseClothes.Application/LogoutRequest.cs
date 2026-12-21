
namespace WiseClothes.Application;

/// <summary>Logout request.</summary>
/// <param name="RefreshToken">Refresh token to revoke.</param>
public sealed record LogoutRequest(string RefreshToken);
