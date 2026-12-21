namespace WiseClothes.Domain;

/// <summary>
/// Single-use token emailed for email verification or password reset. Only
/// the SHA-256 hash is stored; the plaintext exists solely in the email link.
/// </summary>
public sealed class UserActionToken
{
    /// <summary>Creates an uninitialized instance for EF Core materialization.</summary>
    public UserActionToken()
    {
    }

    /// <summary>Gets or sets the primary key.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the owning user id.</summary>
    public Guid UserId { get; set; }

    /// <summary>Gets or sets the token purpose.</summary>
    public UserActionPurpose Purpose { get; set; }

    /// <summary>Gets or sets the SHA-256 hex hash of the token.</summary>
    public string TokenHash { get; set; } = string.Empty;

    /// <summary>Gets or sets the expiry timestamp (UTC).</summary>
    public DateTimeOffset ExpiresAtUtc { get; set; }

    /// <summary>Gets or sets when it was redeemed (UTC), if ever.</summary>
    public DateTimeOffset? UsedAtUtc { get; set; }

    /// <summary>Gets or sets the creation timestamp (UTC).</summary>
    public DateTimeOffset CreatedAtUtc { get; set; }
}
