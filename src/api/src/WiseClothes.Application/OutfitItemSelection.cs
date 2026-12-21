using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>One item selection in the manual builder.</summary>
/// <param name="ClosetItemId">Closet item id.</param>
/// <param name="Slot">Garment slot.</param>
public sealed record OutfitItemSelection(Guid ClosetItemId, GarmentCategory Slot);
