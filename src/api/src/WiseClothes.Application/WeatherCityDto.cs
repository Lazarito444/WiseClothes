
namespace WiseClothes.Application;

/// <summary>A selectable weather city.</summary>
/// <param name="Id">City code.</param>
/// <param name="Name">City name.</param>
/// <param name="CountryCode">Country code.</param>
/// <param name="Latitude">Latitude.</param>
/// <param name="Longitude">Longitude.</param>
/// <param name="TimeZoneId">IANA zone.</param>
public sealed record WeatherCityDto(string Id, string Name, string CountryCode, double Latitude, double Longitude, string TimeZoneId);
