using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>Tag set confirmed/corrected by the user after a scan (or manual entry).</summary>
/// <param name="Category">Garment category.</param>
/// <param name="Color">Color.</param>
/// <param name="Pattern">Pattern.</param>
/// <param name="Season">Season.</param>
/// <param name="Occasions">Occasions (at least one).</param>
/// <param name="Fit">Fit.</param>
/// <param name="SizeLabel">Optional size label.</param>
/// <param name="SizeSystem">Size system.</param>
/// <param name="Brand">Optional brand.</param>
/// <param name="Notes">Optional notes.</param>
public sealed record ItemTagsRequest(
    GarmentCategory Category,
    ColorCode Color,
    PatternCode Pattern,
    SeasonCode Season,
    IReadOnlyList<OccasionCode> Occasions,
    FitCode Fit,
    string? SizeLabel = null,
    SizeSystem SizeSystem = SizeSystem.US,
    string? Brand = null,
    string? Notes = null);
