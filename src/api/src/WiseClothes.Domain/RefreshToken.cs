namespace WiseClothes.Domain;

/// <summary>
/// A rotating refresh token. Only the SHA-256 hash is stored; each use
/// rotates the token and the presented row is revoked.
/// </summary>
public sealed class RefreshToken
{
    /// <summary>Creates an uninitialized instance for EF Core materialization.</summary>
    public RefreshToken()
    {
    }

    /// <summary>Gets or sets the primary key.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the owning user id.</summary>
    public Guid UserId { get; set; }

    /// <summary>Gets or sets the owning user.</summary>
    public User? User { get; set; }

    /// <summary>Gets or sets the SHA-256 hex hash of the token.</summary>
    public string TokenHash { get; set; } = string.Empty;

    /// <summary>Gets or sets the expiry timestamp (UTC).</summary>
    public DateTimeOffset ExpiresAtUtc { get; set; }

    /// <summary>Gets or sets the revocation timestamp (UTC), if revoked.</summary>
    public DateTimeOffset? RevokedAtUtc { get; set; }

    /// <summary>Gets or sets the creation timestamp (UTC).</summary>
    public DateTimeOffset CreatedAtUtc { get; set; }
}
