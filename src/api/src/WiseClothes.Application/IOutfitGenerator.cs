using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>
/// Outfit generation port. The v1 rule-based implementation lives in
/// Application; an AI provider can replace it behind this interface.
/// </summary>
public interface IOutfitGenerator
{
    /// <summary>Generates outfit plans from the user's closet.</summary>
    /// <param name="items">Confirmed, non-deleted closet items.</param>
    /// <param name="request">Generation parameters.</param>
    /// <param name="seed">Variation seed (usually the generation id).</param>
    /// <returns>Up to the requested number of distinct plans.</returns>
    IReadOnlyList<GeneratedOutfitPlan> Generate(IReadOnlyList<ClosetItem> items, OutfitGenerationRequest request, Guid seed);
}
