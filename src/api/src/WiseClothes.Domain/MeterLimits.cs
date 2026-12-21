namespace WiseClothes.Domain;

/// <summary>
/// Server-enforced usage limits (monetization meters). Free and Premium
/// users share the scan and closet limits; only outfit generation differs.
/// </summary>
public static class MeterLimits
{
    /// <summary>Maximum successfully tagged scans per user per local month.</summary>
    public const int MaxScansPerMonth = 300;

    /// <summary>Maximum items in a user's closet.</summary>
    public const int MaxClosetItems = 300;

    /// <summary>Maximum generated outfits per week on the free tier.</summary>
    public const int FreeGenerationsPerWeek = 10;
}
