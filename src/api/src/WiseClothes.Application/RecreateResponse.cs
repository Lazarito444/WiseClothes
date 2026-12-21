using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>Recreation result: the new outfit plus slots with no closet match.</summary>
/// <param name="Outfit">Recreated outfit from the caller's closet.</param>
/// <param name="UnmatchedSlots">Slots that could not be matched.</param>
public sealed record RecreateResponse(OutfitDto Outfit, IReadOnlyList<GarmentCategory> UnmatchedSlots);
