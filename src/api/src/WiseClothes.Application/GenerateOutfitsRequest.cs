using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>Outfit generation request; each outfit shown counts once.</summary>
/// <param name="Occasion">Target occasion.</param>
/// <param name="Date">Planned date for weather/season (defaults to today UTC).</param>
/// <param name="CityId">Weather city (defaults to the user's preferred city).</param>
/// <param name="Count">Number of outfits to show (1..5, default 3).</param>
public sealed record GenerateOutfitsRequest(
    OccasionCode Occasion = OccasionCode.Casual,
    DateOnly? Date = null,
    string? CityId = null,
    int Count = 3);
