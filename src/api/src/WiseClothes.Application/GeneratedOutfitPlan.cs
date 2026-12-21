
namespace WiseClothes.Application;

/// <summary>One planned outfit: slot to closet item id.</summary>
/// <param name="Selections">Slot/item pairs.</param>
public sealed record GeneratedOutfitPlan(IReadOnlyList<OutfitItemSelection> Selections);
