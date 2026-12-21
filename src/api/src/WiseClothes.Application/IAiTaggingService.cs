
namespace WiseClothes.Application;

/// <summary>AI tagging/cutout port; a real ML provider replaces the heuristic adapter.</summary>
public interface IAiTaggingService
{
    /// <summary>Analyzes one uploaded photo.</summary>
    /// <param name="image">Raw uploaded image bytes stream.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The tagging result.</returns>
    Task<AiTaggingResult> AnalyzeAsync(Stream image, CancellationToken cancellationToken = default);
}
