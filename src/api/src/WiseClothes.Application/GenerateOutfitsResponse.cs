
namespace WiseClothes.Application;

/// <summary>Generator result plus the weather used and remaining meter.</summary>
/// <param name="Outfits">Generated outfits (each counted).</param>
/// <param name="Weather">Weather snapshot used, if a city/date applied.</param>
/// <param name="Meters">Meter snapshot after counting.</param>
public sealed record GenerateOutfitsResponse(
    IReadOnlyList<OutfitDto> Outfits,
    WeatherForecastResult? Weather,
    MeterSummary Meters);
