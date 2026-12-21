namespace WiseClothes.Application;

/// <summary>Auth configuration supplied by the host composition root.</summary>
/// <param name="RequireInviteCode">Whether registration needs an invite code (invite beta).</param>
/// <param name="DevActivationEnabled">Whether the Development-only Premium activation endpoint works.</param>
public sealed record AuthSettings(bool RequireInviteCode, bool DevActivationEnabled);
