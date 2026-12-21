using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>One item placed in an outfit.</summary>
/// <param name="OutfitItemId">Membership id (used for swaps).</param>
/// <param name="ClosetItemId">Item id.</param>
/// <param name="Slot">Garment slot.</param>
/// <param name="Category">Item category.</param>
/// <param name="Color">Item color.</param>
/// <param name="CutoutUrl">Cutout image URL.</param>
/// <param name="ThumbnailUrl">Thumbnail URL.</param>
/// <param name="HasUnconfirmedTags">Whether tags await confirmation.</param>
public sealed record OutfitItemDto(
    Guid OutfitItemId,
    Guid ClosetItemId,
    GarmentCategory Slot,
    GarmentCategory Category,
    ColorCode Color,
    string? CutoutUrl,
    string? ThumbnailUrl,
    bool HasUnconfirmedTags);
