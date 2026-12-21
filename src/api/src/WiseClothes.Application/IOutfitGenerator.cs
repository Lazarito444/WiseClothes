using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>
/// Outfit generation port. The v1 rule-based implementation lives in
/// Application; a local LLM (Ollama) or a cloud AI provider can replace it
/// behind this interface. Async so model-backed generators never block.
/// </summary>
public interface IOutfitGenerator
{
    /// <summary>Generates outfit plans from the user's closet.</summary>
    /// <param name="items">Confirmed, non-deleted closet items.</param>
    /// <param name="request">Generation parameters.</param>
    /// <param name="seed">Variation seed (usually the generation id).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Up to the requested number of distinct plans.</returns>
    Task<IReadOnlyList<GeneratedOutfitPlan>> GenerateAsync(
        IReadOnlyList<ClosetItem> items,
        OutfitGenerationRequest request,
        Guid seed,
        CancellationToken cancellationToken = default);
}
