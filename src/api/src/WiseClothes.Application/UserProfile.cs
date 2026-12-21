using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>Public user profile returned by the API.</summary>
/// <param name="Id">User id.</param>
/// <param name="Email">Email.</param>
/// <param name="DisplayName">Display name.</param>
/// <param name="Locale">Locale code (en-US, es, pt-BR).</param>
/// <param name="TimeZoneId">IANA time zone id.</param>
/// <param name="PreferredCityId">Preferred weather city id, if any.</param>
/// <param name="TemperatureUnit">Temperature unit preference.</param>
/// <param name="DefaultSizeSystem">Default size system.</param>
/// <param name="SubscriptionTier">Server-validated tier.</param>
/// <param name="PremiumExpiresAtUtc">Premium expiry, if time-boxed.</param>
/// <param name="Meters">Current meter snapshot.</param>
public sealed record UserProfile(
    Guid Id,
    string Email,
    string DisplayName,
    string Locale,
    string TimeZoneId,
    string? PreferredCityId,
    TemperatureUnit TemperatureUnit,
    SizeSystem DefaultSizeSystem,
    SubscriptionTier SubscriptionTier,
    DateTimeOffset? PremiumExpiresAtUtc,
    MeterSummary Meters);
