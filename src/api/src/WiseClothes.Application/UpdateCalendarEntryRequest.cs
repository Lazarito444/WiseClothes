using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>Update a calendar entry; null fields stay unchanged.</summary>
/// <param name="OutfitId">New outfit id.</param>
/// <param name="Date">New date.</param>
/// <param name="Kind">New kind.</param>
/// <param name="Notes">New notes.</param>
/// <param name="CityId">City to re-snapshot weather from.</param>
public sealed record UpdateCalendarEntryRequest(
    Guid? OutfitId = null,
    DateOnly? Date = null,
    CalendarEntryKind? Kind = null,
    string? Notes = null,
    string? CityId = null);
