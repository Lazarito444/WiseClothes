namespace WiseClothes.Domain;

/// <summary>
/// A registered user. There is deliberately no gender field: the taxonomy is
/// garment-based (tops, bottoms, layers, footwear) with fit attributes.
/// </summary>
public sealed class User
{
    /// <summary>Creates an uninitialized instance for EF Core materialization.</summary>
    public User()
    {
    }

    /// <summary>Gets or sets the primary key.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the normalized (lowercase, trimmed) email.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Gets or sets the display name.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Gets or sets the BCrypt password hash. Never returned by the API.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the UI locale code: en-US, es (LatAm), or pt-BR. The API
    /// stores it for emails/push; tag/occasion/error localization happens in
    /// the clients from language-neutral codes.
    /// </summary>
    public string Locale { get; set; } = "en-US";

    /// <summary>
    /// Gets or sets the user's IANA time zone id. Meter windows (weekly reset
    /// Monday 00:00, monthly reset) are computed in this zone.
    /// </summary>
    public string TimeZoneId { get; set; } = "UTC";

    /// <summary>Gets or sets the weather city id (see <see cref="WeatherCities"/>), if picked.</summary>
    public string? PreferredCityId { get; set; }

    /// <summary>Gets or sets the temperature unit preference.</summary>
    public TemperatureUnit TemperatureUnit { get; set; } = TemperatureUnit.Fahrenheit;

    /// <summary>Gets or sets the default size system for new items.</summary>
    public SizeSystem DefaultSizeSystem { get; set; } = SizeSystem.US;

    /// <summary>Gets or sets the server-validated subscription tier.</summary>
    public SubscriptionTier SubscriptionTier { get; set; } = SubscriptionTier.Free;

    /// <summary>
    /// Gets or sets when Premium expires (UTC), when tier is Premium via a
    /// time-boxed grant; null means an open-ended entitlement.
    /// </summary>
    public DateTimeOffset? PremiumExpiresAtUtc { get; set; }

    /// <summary>Gets or sets the Stripe customer id, if billing is linked.</summary>
    public string? StripeCustomerId { get; set; }

    /// <summary>Gets or sets the Stripe subscription id, if subscribed.</summary>
    public string? StripeSubscriptionId { get; set; }

    /// <summary>Gets or sets the account creation timestamp (UTC).</summary>
    public DateTimeOffset CreatedAtUtc { get; set; }

    /// <summary>Gets or sets soft-delete flag; deleted users cannot sign in.</summary>
    public bool IsDeleted { get; set; }

    /// <summary>Gets whether Premium is currently effective at <paramref name="nowUtc"/>.</summary>
    /// <param name="nowUtc">Current instant in UTC.</param>
    /// <returns>True when the tier is Premium and not expired.</returns>
    public bool IsPremiumAt(DateTimeOffset nowUtc) =>
        SubscriptionTier == SubscriptionTier.Premium &&
        (PremiumExpiresAtUtc is null || PremiumExpiresAtUtc.Value > nowUtc);
}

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
