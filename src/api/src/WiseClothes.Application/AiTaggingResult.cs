using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>
/// Result of AI tagging one photo. On failure <see cref="ErrorCode"/> is a
/// language-neutral code (e.g. image_too_blurry) and the scan stays free.
/// </summary>
/// <param name="Success">Whether tagging succeeded.</param>
/// <param name="ErrorCode">Language-neutral error code when failed.</param>
/// <param name="Category">Suggested garment category.</param>
/// <param name="Color">Suggested dominant color.</param>
/// <param name="Pattern">Suggested pattern.</param>
/// <param name="Season">Suggested season.</param>
/// <param name="Occasion">Suggested occasion.</param>
/// <param name="Confidence">Overall suggestion confidence (0..1).</param>
/// <param name="Images">Processed images when successful.</param>
public sealed record AiTaggingResult(
    bool Success,
    string? ErrorCode,
    GarmentCategory Category,
    ColorCode Color,
    PatternCode Pattern,
    SeasonCode Season,
    OccasionCode Occasion,
    double Confidence,
    ProcessedImages? Images);
