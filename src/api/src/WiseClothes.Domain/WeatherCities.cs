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

/// <summary>
/// Static catalog of supported Americas cities (launch markets: US, MX, BR,
/// plus major LatAm and Canadian cities). Extend as markets grow; ids are
/// stable and stored on calendar entries.
/// </summary>
public static class WeatherCities
{
    /// <summary>All supported cities, ordered by country then name.</summary>
    public static IReadOnlyList<WeatherCity> All { get; } = new[]
    {
        new WeatherCity("atlanta", "Atlanta", "US", 33.7490, -84.3880, "America/New_York"),
        new WeatherCity("austin", "Austin", "US", 30.2672, -97.7431, "America/Chicago"),
        new WeatherCity("bogota", "Bogotá", "CO", 4.7109, -74.0721, "America/Bogota"),
        new WeatherCity("brasilia", "Brasília", "BR", -15.8267, -47.9218, "America/Sao_Paulo"),
        new WeatherCity("buenos_aires", "Buenos Aires", "AR", -34.6037, -58.3816, "America/Argentina/Buenos_Aires"),
        new WeatherCity("chicago", "Chicago", "US", 41.8781, -87.6298, "America/Chicago"),
        new WeatherCity("denver", "Denver", "US", 39.7392, -104.9903, "America/Denver"),
        new WeatherCity("guadalajara", "Guadalajara", "MX", 20.6597, -103.3496, "America/Mexico_City"),
        new WeatherCity("houston", "Houston", "US", 29.7604, -95.3698, "America/Chicago"),
        new WeatherCity("lima", "Lima", "PE", -12.0464, -77.0428, "America/Lima"),
        new WeatherCity("los_angeles", "Los Angeles", "US", 34.0522, -118.2437, "America/Los_Angeles"),
        new WeatherCity("miami", "Miami", "US", 25.7617, -80.1918, "America/New_York"),
        new WeatherCity("mexico_city", "Mexico City", "MX", 19.4326, -99.1332, "America/Mexico_City"),
        new WeatherCity("monterrey", "Monterrey", "MX", 25.6866, -100.3161, "America/Monterrey"),
        new WeatherCity("new_york", "New York", "US", 40.7128, -74.0060, "America/New_York"),
        new WeatherCity("rio_de_janeiro", "Rio de Janeiro", "BR", -22.9068, -43.1729, "America/Sao_Paulo"),
        new WeatherCity("santiago", "Santiago", "CL", -33.4489, -70.6693, "America/Santiago"),
        new WeatherCity("sao_paulo", "São Paulo", "BR", -23.5505, -46.6333, "America/Sao_Paulo"),
        new WeatherCity("seattle", "Seattle", "US", 47.6062, -122.3321, "America/Los_Angeles"),
        new WeatherCity("toronto", "Toronto", "CA", 43.6511, -79.3470, "America/Toronto"),
        new WeatherCity("vancouver", "Vancouver", "CA", 49.2827, -123.1207, "America/Vancouver"),
    };

    /// <summary>Finds a city by id, or <see langword="null"/> when unknown.</summary>
    /// <param name="id">Stable city code.</param>
    /// <returns>The matching city, if any.</returns>
    public static WeatherCity? Find(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        foreach (WeatherCity city in All)
        {
            if (string.Equals(city.Id, id, StringComparison.OrdinalIgnoreCase))
            {
                return city;
            }
        }

        return null;
    }
}
