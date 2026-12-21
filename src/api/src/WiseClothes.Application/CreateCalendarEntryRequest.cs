using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>Create a calendar entry (weather is snapshotted now).</summary>
/// <param name="OutfitId">Outfit id.</param>
/// <param name="Date">Calendar date.</param>
/// <param name="Kind">Planned (default) or Worn.</param>
/// <param name="Notes">Optional notes.</param>
/// <param name="CityId">Weather city (defaults to preferred city).</param>
public sealed record CreateCalendarEntryRequest(
    Guid OutfitId,
    DateOnly Date,
    CalendarEntryKind Kind = CalendarEntryKind.Planned,
    string? Notes = null,
    string? CityId = null);
