using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>
/// Outfit generation inputs evaluated against confirmed closet items.
/// </summary>
/// <param name="Occasion">Target occasion.</param>
/// <param name="Season">Target season.</param>
/// <param name="TempMaxC">Forecast daytime high, if known.</param>
/// <param name="ConditionCode">Forecast condition code, if known.</param>
/// <param name="Count">Outfits to produce.</param>
public sealed record OutfitGenerationRequest(
    OccasionCode Occasion,
    SeasonCode Season,
    double? TempMaxC,
    string? ConditionCode,
    int Count);
