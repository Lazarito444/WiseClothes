
namespace WiseClothes.Application;

/// <summary>Usage meter snapshot for one user, evaluated now.</summary>
/// <param name="ScansUsedThisMonth">Successfully tagged scans this local month.</param>
/// <param name="ScansLimitPerMonth">Monthly scan limit (300).</param>
/// <param name="ClosetItemCount">Current closet size.</param>
/// <param name="ClosetLimit">Closet limit (300).</param>
/// <param name="GenerationsUsedThisWeek">Generated outfits shown this local week.</param>
/// <param name="GenerationsLimitThisWeek">Weekly generation limit, or -1 for unlimited.</param>
/// <param name="IsPremium">Whether Premium is currently effective.</param>
public sealed record MeterSummary(
    int ScansUsedThisMonth,
    int ScansLimitPerMonth,
    int ClosetItemCount,
    int ClosetLimit,
    int GenerationsUsedThisWeek,
    int GenerationsLimitThisWeek,
    bool IsPremium);
