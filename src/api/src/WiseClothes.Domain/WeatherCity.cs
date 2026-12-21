namespace WiseClothes.Domain;

/// <summary>
/// A selectable city for weather recommendations. Users pick a city; the
/// app never requires precise GPS (privacy rule). Coordinates feed the
/// weather provider; <see cref="TimeZoneId"/> is the city's IANA zone.
/// </summary>
/// <param name="Id">Stable language-neutral city code.</param>
/// <param name="Name">City display name (proper noun, not localized).</param>
/// <param name="CountryCode">ISO 3166-1 alpha-2 country code.</param>
/// <param name="Latitude">City latitude.</param>
/// <param name="Longitude">City longitude.</param>
/// <param name="TimeZoneId">IANA time zone identifier.</param>
public sealed record WeatherCity(
    string Id,
    string Name,
    string CountryCode,
    double Latitude,
    double Longitude,
    string TimeZoneId);
