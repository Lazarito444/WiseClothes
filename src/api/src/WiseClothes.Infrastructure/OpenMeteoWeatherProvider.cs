using System.Globalization;
using System.Text.Json;
using WiseClothes.Application;
using WiseClothes.Domain;

namespace WiseClothes.Infrastructure;

/// <summary>
/// Open-Meteo weather adapter (no API key). On any provider failure it
/// returns a deterministic stub estimate marked <c>Source="stub"</c> so
/// planning continues offline in development; for dates beyond the
/// provider horizon it also estimates instead of failing the request.
/// </summary>
public sealed class OpenMeteoWeatherProvider : IWeatherProvider
{
    private readonly HttpClient _http;

    /// <summary>Creates the provider with a configured client.</summary>
    /// <param name="http">HTTP client (5s timeout configured at registration).</param>
    public OpenMeteoWeatherProvider(HttpClient http)
    {
        _http = http;
    }

    /// <summary>Gets the forecast for a city and date.</summary>
    /// <param name="city">The city.</param>
    /// <param name="date">Forecast date.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The forecast.</returns>
    public async Task<WeatherForecastResult> GetForecastAsync(WeatherCity city, DateOnly date, CancellationToken cancellationToken = default)
    {
        string url = "https://api.open-meteo.com/v1/forecast?latitude="
            + city.Latitude.ToString("0.0000", CultureInfo.InvariantCulture)
            + "&longitude=" + city.Longitude.ToString("0.0000", CultureInfo.InvariantCulture)
            + "&daily=temperature_2m_max,temperature_2m_min,weather_code&timezone=auto&start_date="
            + date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            + "&end_date=" + date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        try
        {
            using (HttpResponseMessage response = await _http.GetAsync(url, cancellationToken).ConfigureAwait(false))
            {
                if (!response.IsSuccessStatusCode)
                {
                    return Stub(city, date);
                }

                string json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                using (JsonDocument doc = JsonDocument.Parse(json))
                {
                    JsonElement daily = doc.RootElement.GetProperty("daily");
                    JsonElement maxes = daily.GetProperty("temperature_2m_max");
                    JsonElement mins = daily.GetProperty("temperature_2m_min");
                    JsonElement codes = daily.GetProperty("weather_code");
                    if (maxes.GetArrayLength() == 0 || maxes[0].ValueKind != JsonValueKind.Number)
                    {
                        return Stub(city, date);
                    }

                    double tempMax = maxes[0].GetDouble();
                    double tempMin = mins.GetArrayLength() > 0 && mins[0].ValueKind == JsonValueKind.Number ? mins[0].GetDouble() : tempMax - 8;
                    int code = codes.GetArrayLength() > 0 && codes[0].ValueKind == JsonValueKind.Number ? codes[0].GetInt32() : 0;
                    return new WeatherForecastResult(city.Id, date, tempMax, tempMin, MapCondition(code), "open-meteo");
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return Stub(city, date);
        }
    }

    /// <summary>Maps a WMO weather code to a language-neutral condition code.</summary>
    /// <param name="code">WMO code.</param>
    /// <returns>Condition code.</returns>
    public static string MapCondition(int code) => code switch
    {
        0 => "clear",
        1 or 2 => "partly_cloudy",
        3 => "cloudy",
        45 or 48 => "fog",
        71 or 73 or 75 or 77 or 85 or 86 => "snow",
        95 or 96 or 99 => "thunderstorm",
        51 or 53 or 55 or 56 or 57 or 61 or 63 or 65 or 66 or 67 or 80 or 81 or 82 => "rain",
        _ => "cloudy",
    };

    private static WeatherForecastResult Stub(WeatherCity city, DateOnly date)
    {
        int seed = (city.Id.GetHashCode() * 31) + (date.Year * 372) + (date.Month * 31) + date.Day;
        Random random = new Random(seed);
        double seasonal = Math.Abs(city.Latitude) * 0.55;
        int month = date.Month;
        bool southernWinter = city.Latitude < 0 && (month >= 6 && month <= 8);
        bool northernWinter = city.Latitude >= 0 && (month == 12 || month == 1 || month == 2);
        double baseTemp = (southernWinter || northernWinter) ? 8 : 27;
        double tempMax = baseTemp - seasonal / 2 + random.NextDouble() * 6;
        string[] conditions = new[] { "clear", "partly_cloudy", "cloudy", "clear", "rain" };
        string condition = conditions[random.Next(conditions.Length)];
        return new WeatherForecastResult(city.Id, date, Math.Round(tempMax, 1), Math.Round(tempMax - 7, 1), condition, "stub");
    }
}
