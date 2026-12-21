namespace WiseClothes.Domain;

/// <summary>
/// An invite code for the community invite beta. Only a hash is stored.
/// </summary>
public sealed class InviteCode
{
    /// <summary>Creates an uninitialized instance for EF Core materialization.</summary>
    public InviteCode()
    {
    }

    /// <summary>Gets or sets the primary key.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the user who created the code.</summary>
    public Guid CreatedByUserId { get; set; }

    /// <summary>Gets or sets the SHA-256 hex hash of the plaintext code.</summary>
    public string CodeHash { get; set; } = string.Empty;

    /// <summary>Gets or sets the maximum number of redemptions.</summary>
    public int MaxUses { get; set; } = 1;

    /// <summary>Gets or sets how many times the code was redeemed.</summary>
    public int UseCount { get; set; }

    /// <summary>Gets or sets the expiry timestamp (UTC).</summary>
    public DateTimeOffset ExpiresAtUtc { get; set; }

    /// <summary>Gets or sets the creation timestamp (UTC).</summary>
    public DateTimeOffset CreatedAtUtc { get; set; }
}
