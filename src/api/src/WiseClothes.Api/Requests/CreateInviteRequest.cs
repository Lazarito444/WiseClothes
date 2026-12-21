/// <summary>Invite-code creation request.</summary>
/// <param name="MaxUses">Maximum redemptions.</param>
internal sealed record CreateInviteRequest(int? MaxUses);
