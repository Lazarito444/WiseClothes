using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>Profile update; null fields stay unchanged.</summary>
/// <param name="DisplayName">New display name.</param>
/// <param name="Locale">New locale.</param>
/// <param name="TimeZoneId">New IANA zone.</param>
/// <param name="PreferredCityId">New preferred city (empty clears it).</param>
/// <param name="TemperatureUnit">New unit preference.</param>
/// <param name="DefaultSizeSystem">New default size system.</param>
public sealed record UpdateProfileRequest(
    string? DisplayName = null,
    string? Locale = null,
    string? TimeZoneId = null,
    string? PreferredCityId = null,
    TemperatureUnit? TemperatureUnit = null,
    SizeSystem? DefaultSizeSystem = null);
