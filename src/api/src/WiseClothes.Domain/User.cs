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

    /// <summary>Gets or sets when the email was verified (UTC), or null if unverified.</summary>
    public DateTimeOffset? EmailVerifiedAtUtc { get; set; }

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
