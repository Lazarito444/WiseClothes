using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>
/// Weather/city service: exposes the static Americas catalog and fetches
/// provider forecasts. Users pick a city; precise GPS is never required.
/// </summary>
public sealed class WeatherService
{
    private readonly IWeatherProvider _provider;

    /// <summary>Creates the weather service.</summary>
    /// <param name="provider">Weather provider port.</param>
    public WeatherService(IWeatherProvider provider)
    {
        _provider = provider;
    }

    /// <summary>Lists all selectable cities.</summary>
    /// <returns>The catalog.</returns>
    public IReadOnlyList<WeatherCityDto> ListCities()
    {
        List<WeatherCityDto> cities = new List<WeatherCityDto>();
        foreach (WeatherCity city in WeatherCities.All)
        {
            cities.Add(new WeatherCityDto(city.Id, city.Name, city.CountryCode, city.Latitude, city.Longitude, city.TimeZoneId));
        }

        return cities;
    }

    /// <summary>Resolves a city or throws unknown_city.</summary>
    /// <param name="cityId">City code.</param>
    /// <returns>The city.</returns>
    public WeatherCity ResolveCity(string? cityId)
    {
        WeatherCity? city = WeatherCities.Find(cityId);
        if (city is null)
        {
            throw AppException.Validation(ErrorCodes.UnknownCity, "Unknown city.");
        }

        return city;
    }

    /// <summary>Gets a forecast for a city/date.</summary>
    /// <param name="cityId">City code.</param>
    /// <param name="date">Forecast date.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The forecast.</returns>
    public async Task<WeatherForecastResult> GetForecastAsync(string? cityId, DateOnly date, CancellationToken cancellationToken = default)
    {
        WeatherCity city = ResolveCity(cityId);
        WeatherForecastResult forecast = await _provider.GetForecastAsync(city, date, cancellationToken).ConfigureAwait(false);
        return forecast;
    }

    /// <summary>Gets a forecast when a city is known, otherwise null.</summary>
    /// <param name="cityId">City code or null.</param>
    /// <param name="date">Forecast date.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The forecast, if a city applies.</returns>
    public async Task<WeatherForecastResult?> GetForecastOrNullAsync(string? cityId, DateOnly date, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(cityId) || WeatherCities.Find(cityId) is null)
        {
            return null;
        }

        return await GetForecastAsync(cityId, date, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Derives a target season from a temperature, falling back to the
    /// northern-hemisphere month season (flipped for southern cities).
    /// </summary>
    /// <param name="tempMaxC">Forecast high, if known.</param>
    /// <param name="date">Date being planned for.</param>
    /// <param name="city">City, if known (its hemisphere flips seasons).</param>
    /// <returns>The season.</returns>
    public static SeasonCode SeasonFor(double? tempMaxC, DateOnly date, WeatherCity? city)
    {
        if (tempMaxC.HasValue)
        {
            double temp = tempMaxC.Value;
            if (temp >= 26)
            {
                return SeasonCode.Summer;
            }

            if (temp >= 18)
            {
                return SeasonCode.Spring;
            }

            if (temp >= 10)
            {
                return SeasonCode.AllSeason;
            }

            return SeasonCode.Winter;
        }

        int month = date.Month;
        bool southern = city is not null && city.Latitude < 0;
        SeasonCode northern = month switch
        {
            3 or 4 or 5 => SeasonCode.Spring,
            6 or 7 or 8 => SeasonCode.Summer,
            9 or 10 or 11 => SeasonCode.Autumn,
            _ => SeasonCode.Winter,
        };
        if (!southern)
        {
            return northern;
        }

        return northern switch
        {
            SeasonCode.Spring => SeasonCode.Autumn,
            SeasonCode.Summer => SeasonCode.Winter,
            SeasonCode.Autumn => SeasonCode.Spring,
            _ => SeasonCode.Summer,
        };
    }
}
