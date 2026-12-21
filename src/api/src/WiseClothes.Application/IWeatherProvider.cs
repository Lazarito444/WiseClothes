using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>Weather provider port (Open-Meteo in dev, no API key needed).</summary>
public interface IWeatherProvider
{
    /// <summary>Gets the forecast for a city and date.</summary>
    /// <param name="city">The city.</param>
    /// <param name="date">Forecast date.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The forecast.</returns>
    Task<WeatherForecastResult> GetForecastAsync(WeatherCity city, DateOnly date, CancellationToken cancellationToken = default);
}
