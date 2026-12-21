
namespace WiseClothes.Application;

/// <summary>Created invite code (plaintext returned once).</summary>
/// <param name="Code">Plaintext invite code.</param>
/// <param name="ExpiresAtUtc">Expiry (UTC).</param>
public sealed record InviteCodeResponse(string Code, DateTimeOffset ExpiresAtUtc);
