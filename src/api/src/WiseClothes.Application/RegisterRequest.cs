using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>Account registration request.</summary>
/// <param name="Email">Email address.</param>
/// <param name="Password">Password (minimum 8 characters).</param>
/// <param name="DisplayName">Display name.</param>
/// <param name="Locale">Locale code; defaults to en-US.</param>
/// <param name="TimeZoneId">IANA time zone id; defaults to UTC.</param>
/// <param name="PreferredCityId">Optional weather city id.</param>
/// <param name="TemperatureUnit">Optional unit preference.</param>
/// <param name="DefaultSizeSystem">Optional default size system.</param>
/// <param name="InviteCode">Invite code when registration is invite-gated.</param>
public sealed record RegisterRequest(
    string Email,
    string Password,
    string DisplayName,
    string? Locale = null,
    string? TimeZoneId = null,
    string? PreferredCityId = null,
    TemperatureUnit? TemperatureUnit = null,
    SizeSystem? DefaultSizeSystem = null,
    string? InviteCode = null);
