using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>Closet list filter.</summary>
/// <param name="Category">Optional category filter.</param>
/// <param name="Occasion">Optional occasion filter.</param>
/// <param name="UnconfirmedOnly">Only items awaiting tag confirmation.</param>
/// <param name="Page">1-based page.</param>
/// <param name="PageSize">Page size (max 200).</param>
public sealed record ClosetListQuery(
    GarmentCategory? Category = null,
    OccasionCode? Occasion = null,
    bool UnconfirmedOnly = false,
    int Page = 1,
    int PageSize = 50);
