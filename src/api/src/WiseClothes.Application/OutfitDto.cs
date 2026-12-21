using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>An outfit with its items and weather snapshot, if any.</summary>
/// <param name="Id">Outfit id.</param>
/// <param name="Title">Title, if any.</param>
/// <param name="Source">AiGenerated, Manual, or CommunityRecreated.</param>
/// <param name="Occasion">Occasion.</param>
/// <param name="Season">Season.</param>
/// <param name="WeatherCityId">Snapshot city, if any.</param>
/// <param name="WeatherDate">Snapshot date, if any.</param>
/// <param name="WeatherTempMaxC">Snapshot daytime high Celsius, if any.</param>
/// <param name="WeatherCondition">Snapshot condition code, if any.</param>
/// <param name="Items">Outfit items.</param>
/// <param name="CreatedAtUtc">Creation instant.</param>
public sealed record OutfitDto(
    Guid Id,
    string? Title,
    OutfitSource Source,
    OccasionCode Occasion,
    SeasonCode Season,
    string? WeatherCityId,
    DateOnly? WeatherDate,
    double? WeatherTempMaxC,
    string? WeatherCondition,
    IReadOnlyList<OutfitItemDto> Items,
    DateTimeOffset CreatedAtUtc);
