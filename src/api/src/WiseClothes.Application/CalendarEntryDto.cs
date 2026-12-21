using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>A calendar day entry with its outfit.</summary>
/// <param name="Id">Entry id.</param>
/// <param name="Date">Calendar date.</param>
/// <param name="Kind">Planned or Worn.</param>
/// <param name="Notes">Notes, if any.</param>
/// <param name="WeatherCityId">Snapshot city, if any.</param>
/// <param name="WeatherTempMaxC">Snapshot high Celsius, if any.</param>
/// <param name="WeatherCondition">Snapshot condition, if any.</param>
/// <param name="Outfit">The outfit for that day.</param>
public sealed record CalendarEntryDto(
    Guid Id,
    DateOnly Date,
    CalendarEntryKind Kind,
    string? Notes,
    string? WeatherCityId,
    double? WeatherTempMaxC,
    string? WeatherCondition,
    OutfitDto Outfit);
