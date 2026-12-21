using System.Text.Json;
using WiseClothes.Application;
using WiseClothes.Domain;

namespace WiseClothes.Infrastructure;

/// <summary>
/// Local-LLM garment tagging (Ollama vision model) layered over the
/// heuristic adapter: the heuristic validates the photo, rejects retakes,
/// and produces the cutout/thumbnail (an LLM cannot segment); the vision
/// model then refines category/color/pattern/season/occasion. Any model
/// failure keeps the heuristic tags, so scans never break because of AI.
/// </summary>
public sealed class OllamaAiTaggingService : IAiTaggingService
{
    private readonly HeuristicAiTaggingService _heuristic;
    private readonly OllamaClient _ollama;
    private readonly AiSettings _settings;

    /// <summary>Creates the tagging service.</summary>
    /// <param name="heuristic">Heuristic adapter for validation and image processing.</param>
    /// <param name="ollama">Ollama client.</param>
    /// <param name="settings">AI settings.</param>
    public OllamaAiTaggingService(HeuristicAiTaggingService heuristic, OllamaClient ollama, AiSettings settings)
    {
        _heuristic = heuristic;
        _ollama = ollama;
        _settings = settings;
    }

    /// <summary>Analyzes one uploaded photo: heuristic first, then the local vision model.</summary>
    /// <param name="image">Raw image stream.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The tagging result.</returns>
    public async Task<AiTaggingResult> AnalyzeAsync(Stream image, CancellationToken cancellationToken = default)
    {
        using (MemoryStream buffer = new MemoryStream())
        {
            await image.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
            byte[] bytes = buffer.ToArray();

            AiTaggingResult baseline;
            using (MemoryStream forHeuristic = new MemoryStream(bytes))
            {
                baseline = await _heuristic.AnalyzeAsync(forHeuristic, cancellationToken).ConfigureAwait(false);
            }

            if (!baseline.Success)
            {
                // Retakes are decided by the heuristic validator (free).
                return baseline;
            }

            string prompt = "You are a wardrobe tagger. Look at the garment photo and reply as JSON exactly: "
                + "{\"category\":\"Top|Bottom|Layer|Outerwear|Footwear|Dress|Accessory\","
                + "\"color\":\"Black|White|Gray|Brown|Beige|Red|Orange|Yellow|Green|Blue|Navy|Purple|Pink|Multicolor\","
                + "\"pattern\":\"Solid|Striped|Checkered|Floral|Graphic|PolkaDot|Animal|Abstract\","
                + "\"season\":\"Spring|Summer|Autumn|Winter|AllSeason\","
                + "\"occasion\":\"Casual|Work|Formal|Sport|Evening|Beach|Home|Travel\"}. "
                + "Pick the single most likely garment category, dominant color, pattern, season and occasion.";
            string? raw = await _ollama
                .CompleteJsonAsync(_settings.OllamaVisionModel, prompt, Convert.ToBase64String(bytes), cancellationToken)
                .ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(raw))
            {
                return baseline;
            }

            try
            {
                using (JsonDocument doc = JsonDocument.Parse(raw))
                {
                    JsonElement root = doc.RootElement;
                    GarmentCategory category = Parse(root, "category", baseline.Category);
                    ColorCode color = Parse(root, "color", baseline.Color);
                    PatternCode pattern = Parse(root, "pattern", baseline.Pattern);
                    SeasonCode season = Parse(root, "season", baseline.Season);
                    OccasionCode occasion = Parse(root, "occasion", baseline.Occasion);
                    return new AiTaggingResult(
                        true,
                        null,
                        category,
                        color,
                        pattern,
                        season,
                        occasion,
                        Math.Max(baseline.Confidence, 0.7),
                        baseline.Images);
                }
            }
            catch (JsonException)
            {
                return baseline;
            }
        }
    }

    private static T Parse<T>(JsonElement root, string property, T fallback)
        where T : struct, Enum
    {
        if (root.TryGetProperty(property, out JsonElement value)
            && value.ValueKind == JsonValueKind.String
            && Enum.TryParse(value.GetString(), ignoreCase: true, out T parsed)
            && Enum.IsDefined(parsed))
        {
            return parsed;
        }

        return fallback;
    }
}
