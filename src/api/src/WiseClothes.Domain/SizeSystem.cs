namespace WiseClothes.Domain;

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
