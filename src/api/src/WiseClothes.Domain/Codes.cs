namespace WiseClothes.Domain;

/// <summary>
/// Language-neutral garment category codes. The API returns these codes and
/// each client localizes them (en-US, es-LatAm, pt-BR).
/// </summary>
public enum GarmentCategory
{
    /// <summary>Upper-body garments such as shirts and blouses.</summary>
    Top,

    /// <summary>Lower-body garments such as trousers and skirts.</summary>
    Bottom,

    /// <summary>Mid layers such as cardigans and hoodies.</summary>
    Layer,

    /// <summary>Outer shells such as jackets and coats.</summary>
    Outerwear,

    /// <summary>Shoes and other footwear.</summary>
    Footwear,

    /// <summary>One-piece garments such as dresses and jumpsuits.</summary>
    Dress,

    /// <summary>Accessories such as hats, belts, and bags.</summary>
    Accessory,
}

/// <summary>Language-neutral dominant color codes for closet items.</summary>
public enum ColorCode
{
    /// <summary>Unknown or not yet tagged color.</summary>
    Unknown,

    /// <summary>Black.</summary>
    Black,

    /// <summary>White.</summary>
    White,

    /// <summary>Gray.</summary>
    Gray,

    /// <summary>Brown.</summary>
    Brown,

    /// <summary>Beige and tan tones.</summary>
    Beige,

    /// <summary>Red.</summary>
    Red,

    /// <summary>Orange.</summary>
    Orange,

    /// <summary>Yellow.</summary>
    Yellow,

    /// <summary>Green.</summary>
    Green,

    /// <summary>Blue.</summary>
    Blue,

    /// <summary>Navy blue.</summary>
    Navy,

    /// <summary>Purple.</summary>
    Purple,

    /// <summary>Pink.</summary>
    Pink,

    /// <summary>Multiple prominent colors.</summary>
    Multicolor,
}

/// <summary>Language-neutral pattern codes for closet items.</summary>
public enum PatternCode
{
    /// <summary>Unknown or not yet tagged pattern.</summary>
    Unknown,

    /// <summary>Single solid color.</summary>
    Solid,

    /// <summary>Striped pattern.</summary>
    Striped,

    /// <summary>Checkered or plaid pattern.</summary>
    Checkered,

    /// <summary>Floral pattern.</summary>
    Floral,

    /// <summary>Printed graphic or logo.</summary>
    Graphic,

    /// <summary>Polka dot pattern.</summary>
    PolkaDot,

    /// <summary>Animal print pattern.</summary>
    Animal,

    /// <summary>Abstract pattern.</summary>
    Abstract,
}

/// <summary>Language-neutral season codes for closet items and outfits.</summary>
public enum SeasonCode
{
    /// <summary>Spring season.</summary>
    Spring,

    /// <summary>Summer season.</summary>
    Summer,

    /// <summary>Autumn season.</summary>
    Autumn,

    /// <summary>Winter season.</summary>
    Winter,

    /// <summary>Suitable for every season.</summary>
    AllSeason,
}

/// <summary>Language-neutral occasion codes for items and outfits.</summary>
public enum OccasionCode
{
    /// <summary>Everyday casual.</summary>
    Casual,

    /// <summary>Work or office.</summary>
    Work,

    /// <summary>Formal events.</summary>
    Formal,

    /// <summary>Sport and exercise.</summary>
    Sport,

    /// <summary>Evening or night out.</summary>
    Evening,

    /// <summary>Beach and warm weather leisure.</summary>
    Beach,

    /// <summary>At home.</summary>
    Home,

    /// <summary>Travel.</summary>
    Travel,
}

/// <summary>Fit attribute codes; the taxonomy is garment-based, never gendered.</summary>
public enum FitCode
{
    /// <summary>Unknown fit.</summary>
    Unknown,

    /// <summary>Regular fit.</summary>
    Regular,

    /// <summary>Slim fit.</summary>
    Slim,

    /// <summary>Relaxed fit.</summary>
    Relaxed,

    /// <summary>Oversized fit.</summary>
    Oversized,

    /// <summary>Tailored fit.</summary>
    Tailored,
}

/// <summary>
/// Size systems a size label belongs to. Sizes are always stored together
/// with their system (US/MX/BR/EU/UK) and never converted implicitly.
/// </summary>
public enum SizeSystem
{
    /// <summary>United States sizing.</summary>
    US,

    /// <summary>Mexico sizing.</summary>
    MX,

    /// <summary>Brazil sizing.</summary>
    BR,

    /// <summary>European Union sizing.</summary>
    EU,

    /// <summary>United Kingdom sizing.</summary>
    UK,

    /// <summary>International letter sizing (XS/S/M/L...).</summary>
    International,
}

/// <summary>Lifecycle states of an asynchronous closet scan.</summary>
public enum ScanStatus
{
    /// <summary>Queued, waiting for the scan processor.</summary>
    Pending,

    /// <summary>Currently being tagged by the processor.</summary>
    Processing,

    /// <summary>Successfully tagged; the scan counts toward the monthly meter.</summary>
    Tagged,

    /// <summary>Rejected (blurry/too small/corrupt); a retake is needed and it is free.</summary>
    NeedsRetake,

    /// <summary>Processing failed unexpectedly; a retry is needed.</summary>
    Failed,
}

/// <summary>Where an outfit came from.</summary>
public enum OutfitSource
{
    /// <summary>Produced by the outfit generator (metered per outfit shown).</summary>
    AiGenerated,

    /// <summary>Assembled manually in the outfit builder (free).</summary>
    Manual,

    /// <summary>Recreated from a community outfit using the user's own closet.</summary>
    CommunityRecreated,
}

/// <summary>Whether a calendar entry is a plan or a worn outfit log.</summary>
public enum CalendarEntryKind
{
    /// <summary>Planned for that day.</summary>
    Planned,

    /// <summary>Actually worn that day.</summary>
    Worn,
}

/// <summary>Subscription tier. Premium is validated and stored server-side.</summary>
public enum SubscriptionTier
{
    /// <summary>Free tier (10 generated outfits per week).</summary>
    Free,

    /// <summary>Premium tier (unlimited generated outfits).</summary>
    Premium,
}

/// <summary>Temperature display unit preference (F for US, C for MX/BR).</summary>
public enum TemperatureUnit
{
    /// <summary>Fahrenheit.</summary>
    Fahrenheit,

    /// <summary>Celsius.</summary>
    Celsius,
}

/// <summary>Image roles stored per closet item.</summary>
public enum ItemImageRole
{
    /// <summary>The user's original photo.</summary>
    Original,

    /// <summary>The background-removed cutout used in outfits and community.</summary>
    Cutout,

    /// <summary>A small thumbnail derived from the original.</summary>
    Thumbnail,
}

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
