using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>Add an item to an outfit (free).</summary>
/// <param name="ClosetItemId">Item id.</param>
/// <param name="Slot">Garment slot.</param>
public sealed record AddOutfitItemRequest(Guid ClosetItemId, GarmentCategory Slot);
