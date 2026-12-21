using WiseClothes.Domain;

/// <summary>Outfit patch request.</summary>
/// <param name="Title">New title.</param>
/// <param name="Occasion">New occasion.</param>
/// <param name="Season">New season.</param>
internal sealed record UpdateOutfitRequest(string? Title, OccasionCode? Occasion, SeasonCode? Season);
