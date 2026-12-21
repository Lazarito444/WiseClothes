using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>Manual outfit creation request (free, unmetered).</summary>
/// <param name="Items">Selected items.</param>
/// <param name="Occasion">Occasion.</param>
/// <param name="Season">Season.</param>
/// <param name="Title">Optional title.</param>
public sealed record CreateOutfitRequest(
    IReadOnlyList<OutfitItemSelection> Items,
    OccasionCode Occasion = OccasionCode.Casual,
    SeasonCode Season = SeasonCode.AllSeason,
    string? Title = null);
