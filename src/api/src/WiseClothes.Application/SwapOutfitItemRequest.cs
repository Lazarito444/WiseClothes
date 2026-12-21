
namespace WiseClothes.Application;

/// <summary>Swap one outfit item for another closet item (free).</summary>
/// <param name="OutfitItemId">Membership to replace.</param>
/// <param name="NewClosetItemId">Replacement item id.</param>
public sealed record SwapOutfitItemRequest(Guid OutfitItemId, Guid NewClosetItemId);
