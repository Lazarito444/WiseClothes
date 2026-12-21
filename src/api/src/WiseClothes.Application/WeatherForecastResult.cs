
namespace WiseClothes.Application;

/// <summary>A one-day weather forecast for a city.</summary>
/// <param name="CityId">City code the forecast belongs to.</param>
/// <param name="Date">Forecast date.</param>
/// <param name="TempMaxC">Daytime high, Celsius.</param>
/// <param name="TempMinC">Nighttime low, Celsius.</param>
/// <param name="ConditionCode">Language-neutral condition (clear, rain, snow...).</param>
/// <param name="Source">Provider identifier (open-meteo or stub fallback).</param>
public sealed record WeatherForecastResult(
    string CityId,
    DateOnly Date,
    double TempMaxC,
    double TempMinC,
    string ConditionCode,
    string Source);
