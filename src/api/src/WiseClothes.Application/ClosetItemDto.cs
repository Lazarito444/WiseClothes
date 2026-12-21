using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>A closet item with confirmed/suggested tags and image URLs.</summary>
/// <param name="Id">Item id.</param>
/// <param name="Category">Garment category code.</param>
/// <param name="Color">Color code.</param>
/// <param name="Pattern">Pattern code.</param>
/// <param name="Season">Season code.</param>
/// <param name="Occasions">Occasion codes.</param>
/// <param name="Fit">Fit code.</param>
/// <param name="SizeLabel">Size label, if any.</param>
/// <param name="SizeSystem">Size system.</param>
/// <param name="Brand">Brand, if any.</param>
/// <param name="Notes">Notes, if any.</param>
/// <param name="HasUnconfirmedTags">True while AI tags await confirm/correct.</param>
/// <param name="Images">Stored images.</param>
/// <param name="CreatedAtUtc">Creation instant.</param>
public sealed record ClosetItemDto(
    Guid Id,
    GarmentCategory Category,
    ColorCode Color,
    PatternCode Pattern,
    SeasonCode Season,
    IReadOnlyList<OccasionCode> Occasions,
    FitCode Fit,
    string? SizeLabel,
    SizeSystem SizeSystem,
    string? Brand,
    string? Notes,
    bool HasUnconfirmedTags,
    IReadOnlyList<ItemImageDto> Images,
    DateTimeOffset CreatedAtUtc);
