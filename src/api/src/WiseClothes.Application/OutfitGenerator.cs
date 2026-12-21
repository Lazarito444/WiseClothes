using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>One planned outfit: slot to closet item id.</summary>
/// <param name="Selections">Slot/item pairs.</param>
public sealed record GeneratedOutfitPlan(IReadOnlyList<OutfitItemSelection> Selections);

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

/// <summary>
/// Deterministic rule-based generator: picks a core (Top+Bottom or Dress),
/// Footwear, and Layer/Outerwear when the weather is cold or wet. Candidates
/// are scored for occasion/season fit and color harmony, then sampled with
/// the caller's seed so repeated generations vary but stay reproducible.
/// </summary>
public sealed class RuleOutfitGenerator : IOutfitGenerator
{
    /// <summary>Generates outfit plans.</summary>
    /// <param name="items">Confirmed closet items.</param>
    /// <param name="request">Generation parameters.</param>
    /// <param name="seed">Variation seed.</param>
    /// <returns>Distinct plans, possibly fewer than requested when the closet is thin.</returns>
    public IReadOnlyList<GeneratedOutfitPlan> Generate(IReadOnlyList<ClosetItem> items, OutfitGenerationRequest request, Guid seed)
    {
        Random random = new Random(seed.GetHashCode());
        List<ClosetItem> usable = items.Where(i => !i.HasUnconfirmedTags && !i.IsDeleted).ToList();

        List<GarmentCategory> slots = RequiredSlots(request);
        bool hasDress = usable.Any(i => i.Category == GarmentCategory.Dress);
        bool hasTopBottom = usable.Any(i => i.Category == GarmentCategory.Top) && usable.Any(i => i.Category == GarmentCategory.Bottom);
        if (!hasTopBottom && !hasDress)
        {
            return new List<GeneratedOutfitPlan>();
        }

        if (!usable.Any(i => i.Category == GarmentCategory.Footwear))
        {
            return new List<GeneratedOutfitPlan>();
        }

        List<GeneratedOutfitPlan> plans = new List<GeneratedOutfitPlan>();
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        int attempts = 0;
        while (plans.Count < Math.Max(1, request.Count) && attempts < 60)
        {
            attempts++;
            List<OutfitItemSelection> selections = new List<OutfitItemSelection>();
            HashSet<Guid> used = new HashSet<Guid>();

            // Occasionally build around a dress instead of separates.
            List<GarmentCategory> attemptSlots = slots;
            if (hasDress && (!hasTopBottom || random.Next(3) == 0))
            {
                attemptSlots = slots.Where(s => s == GarmentCategory.Footwear || s == GarmentCategory.Layer || s == GarmentCategory.Outerwear).ToList();
                attemptSlots.Insert(0, GarmentCategory.Dress);
            }

            foreach (GarmentCategory slot in attemptSlots)
            {
                List<ClosetItem> candidates = usable
                    .Where(i => i.Category == slot && !used.Contains(i.Id))
                    .OrderByDescending(i => Score(i, request, selections, usable))
                    .Take(4)
                    .ToList();
                if (candidates.Count == 0)
                {
                    continue;
                }

                // Weighted pick among the best few keeps results varied but sane.
                int index = candidates.Count == 1 ? 0 : random.Next(candidates.Count);
                ClosetItem pick = candidates[index];
                used.Add(pick.Id);
                selections.Add(new OutfitItemSelection(pick.Id, slot));
            }

            if (selections.Count(s => s.Slot == GarmentCategory.Footwear) == 0)
            {
                continue;
            }

            bool hasCore = selections.Any(s => s.Slot == GarmentCategory.Top)
                || selections.Any(s => s.Slot == GarmentCategory.Dress);
            if (!hasCore)
            {
                continue;
            }

            string signature = string.Join("-", selections.Select(s => s.ClosetItemId.ToString("N")).OrderBy(x => x, StringComparer.Ordinal));
            if (!seen.Add(signature))
            {
                continue;
            }

            plans.Add(new GeneratedOutfitPlan(selections));
        }

        return plans;
    }

    /// <summary>Determines garment slots required for the conditions.</summary>
    /// <param name="request">Generation parameters.</param>
    /// <returns>Slot list in display order.</returns>
    public static List<GarmentCategory> RequiredSlots(OutfitGenerationRequest request)
    {
        List<GarmentCategory> slots = new List<GarmentCategory>
        {
            GarmentCategory.Top,
            GarmentCategory.Bottom,
            GarmentCategory.Footwear,
        };

        bool cold = request.TempMaxC.HasValue && request.TempMaxC.Value < 18;
        bool wet = string.Equals(request.ConditionCode, "rain", StringComparison.OrdinalIgnoreCase)
            || string.Equals(request.ConditionCode, "thunderstorm", StringComparison.OrdinalIgnoreCase)
            || string.Equals(request.ConditionCode, "snow", StringComparison.OrdinalIgnoreCase);
        bool wintry = request.Season == SeasonCode.Winter;

        if (cold || wintry)
        {
            slots.Insert(2, GarmentCategory.Layer);
        }

        if ((request.TempMaxC.HasValue && request.TempMaxC.Value < 8) || (wet && cold) || wintry)
        {
            slots.Add(GarmentCategory.Outerwear);
        }

        return slots;
    }

    private static double Score(ClosetItem candidate, OutfitGenerationRequest request, List<OutfitItemSelection> already, IReadOnlyList<ClosetItem> all)
    {
        double score = 0;
        List<OccasionCode> occasions = candidate.GetOccasions();
        if (occasions.Contains(request.Occasion))
        {
            score += 4;
        }
        else if (occasions.Contains(OccasionCode.Casual))
        {
            score += 1;
        }

        if (candidate.Season == request.Season)
        {
            score += 3;
        }
        else if (candidate.Season == SeasonCode.AllSeason)
        {
            score += 2;
        }

        if (request.TempMaxC.HasValue && candidate.Season == SeasonCode.Summer && request.TempMaxC.Value < 10)
        {
            score -= 3;
        }

        if (request.TempMaxC.HasValue && candidate.Season == SeasonCode.Winter && request.TempMaxC.Value > 27)
        {
            score -= 3;
        }

        foreach (OutfitItemSelection chosen in already)
        {
            ClosetItem? other = all.FirstOrDefault(i => i.Id == chosen.ClosetItemId);
            if (other is not null)
            {
                score += ColorHarmony(other.Color, candidate.Color);
            }
        }

        return score;
    }

    private static double ColorHarmony(ColorCode a, ColorCode b)
    {
        if (a == b)
        {
            return 1.0;
        }

        HashSet<ColorCode> neutrals = new HashSet<ColorCode>
        {
            ColorCode.Black, ColorCode.White, ColorCode.Gray, ColorCode.Brown, ColorCode.Beige, ColorCode.Navy,
        };
        if (neutrals.Contains(a) || neutrals.Contains(b))
        {
            return 1.5;
        }

        // Simple complementary pairs that read well together.
        HashSet<string> pairs = new HashSet<string>(StringComparer.Ordinal)
        {
            "Blue|Brown", "Brown|Blue",
            "Green|Brown", "Brown|Green",
            "Red|Black", "Black|Red",
            "Purple|Gray", "Gray|Purple",
            "Pink|White", "White|Pink",
        };
        return pairs.Contains(a.ToString() + "|" + b.ToString()) ? 1.5 : -0.5;
    }
}
