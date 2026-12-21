using System.Text;
using System.Text.Json;
using WiseClothes.Application;
using WiseClothes.Domain;

namespace WiseClothes.Infrastructure;

/// <summary>
/// Local-LLM outfit generator (Ollama). Prompts the text model with the
/// confirmed closet and the occasion/weather, validates every returned item
/// id and slot, and silently falls back to <see cref="RuleOutfitGenerator"/>
/// when the model is unreachable or produces anything invalid. Metering and
/// persistence stay in Application, unchanged.
/// </summary>
public sealed class OllamaOutfitGenerator : IOutfitGenerator
{
    private readonly RuleOutfitGenerator _fallback;
    private readonly OllamaClient _ollama;
    private readonly AiSettings _settings;

    /// <summary>Creates the generator.</summary>
    /// <param name="fallback">Deterministic rule generator.</param>
    /// <param name="ollama">Ollama client.</param>
    /// <param name="settings">AI settings.</param>
    public OllamaOutfitGenerator(RuleOutfitGenerator fallback, OllamaClient ollama, AiSettings settings)
    {
        _fallback = fallback;
        _ollama = ollama;
        _settings = settings;
    }

    /// <summary>Generates plans with the local model, falling back to rules.</summary>
    /// <param name="items">Confirmed closet items.</param>
    /// <param name="request">Generation parameters.</param>
    /// <param name="seed">Variation seed.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Validated plans.</returns>
    public async Task<IReadOnlyList<GeneratedOutfitPlan>> GenerateAsync(
        IReadOnlyList<ClosetItem> items,
        OutfitGenerationRequest request,
        Guid seed,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<GeneratedOutfitPlan> fallback = await _fallback
            .GenerateAsync(items, request, seed, cancellationToken)
            .ConfigureAwait(false);
        if (items.Count == 0)
        {
            return fallback;
        }

        string prompt = BuildPrompt(items, request);
        string? raw = await _ollama
            .CompleteJsonAsync(_settings.OllamaTextModel, prompt, null, cancellationToken)
            .ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(raw))
        {
            return fallback;
        }

        try
        {
            using (JsonDocument doc = JsonDocument.Parse(raw))
            {
                if (!doc.RootElement.TryGetProperty("outfits", out JsonElement outfits)
                    || outfits.ValueKind != JsonValueKind.Array)
                {
                    return fallback;
                }

                Dictionary<Guid, ClosetItem> byId = items.ToDictionary(i => i.Id);
                List<GeneratedOutfitPlan> plans = new List<GeneratedOutfitPlan>();
                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (JsonElement outfit in outfits.EnumerateArray())
                {
                    if (plans.Count >= Math.Max(1, request.Count))
                    {
                        break;
                    }

                    if (!outfit.TryGetProperty("items", out JsonElement selections)
                        || selections.ValueKind != JsonValueKind.Array)
                    {
                        continue;
                    }

                    List<OutfitItemSelection> picked = new List<OutfitItemSelection>();
                    HashSet<Guid> used = new HashSet<Guid>();
                    bool valid = true;
                    foreach (JsonElement entry in selections.EnumerateArray())
                    {
                        string? idText = entry.TryGetProperty("closetItemId", out JsonElement idElement) ? idElement.GetString() : null;
                        string? slotText = entry.TryGetProperty("slot", out JsonElement slotElement) ? slotElement.GetString() : null;
                        if (!Guid.TryParse(idText, out Guid id)
                            || !byId.TryGetValue(id, out ClosetItem? item)
                            || !Enum.TryParse(slotText, ignoreCase: true, out GarmentCategory slot)
                            || item.Category != slot
                            || !used.Add(id))
                        {
                            valid = false;
                            break;
                        }

                        picked.Add(new OutfitItemSelection(id, slot));
                    }

                    if (!valid
                        || picked.Count < 2
                        || !picked.Any(p => p.Slot == GarmentCategory.Footwear)
                        || !(picked.Any(p => p.Slot == GarmentCategory.Dress)
                            || (picked.Any(p => p.Slot == GarmentCategory.Top)
                                && picked.Any(p => p.Slot == GarmentCategory.Bottom))))
                    {
                        continue;
                    }

                    string signature = string.Join("-", picked.Select(p => p.ClosetItemId.ToString("N")).OrderBy(x => x, StringComparer.Ordinal));
                    if (seen.Add(signature))
                    {
                        plans.Add(new GeneratedOutfitPlan(picked));
                    }
                }

                return plans.Count > 0 ? plans : fallback;
            }
        }
        catch (JsonException)
        {
            return fallback;
        }
    }

    private static string BuildPrompt(IReadOnlyList<ClosetItem> items, OutfitGenerationRequest request)
    {
        StringBuilder closet = new StringBuilder();
        foreach (ClosetItem item in items.Where(i => !i.HasUnconfirmedTags && !i.IsDeleted))
        {
            closet.Append("- id=").Append(item.Id.ToString("D"))
                .Append(" category=").Append(item.Category)
                .Append(" color=").Append(item.Color)
                .Append(" season=").Append(item.Season)
                .Append(" occasions=").Append(string.Join('/', item.GetOccasions()))
                .Append('\n');
        }

        string weather = request.TempMaxC.HasValue
            ? $"{request.TempMaxC.Value:0.#}C {(request.ConditionCode ?? string.Empty)}"
            : "unknown";
        return "You are a stylist. Build " + Math.Max(1, request.Count)
            + " distinct outfits for occasion=" + request.Occasion
            + ", season=" + request.Season
            + ", weather=" + weather + ".\n"
            + "Use ONLY these closet items (by id):\n" + closet
            + "Rules: every outfit needs footwear; either one Dress OR one Top AND one Bottom; "
            + "at most one item per slot (except Accessory); add Layer/Outerwear only when cold or wintry; "
            + "never repeat an item inside an outfit; prefer occasion and season matches.\n"
            + "Reply as JSON exactly: {\"outfits\":[{\"items\":[{\"closetItemId\":\"<id>\",\"slot\":\"Top\"}]}]}";
    }
}
