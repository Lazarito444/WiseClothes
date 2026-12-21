namespace WiseClothes.Domain;

/// <summary>
/// A named set of closet items forming one outfit. Generated outfits are
/// metered once per outfit shown; editing/swapping them afterwards is free.
/// </summary>
public sealed class Outfit
{
    /// <summary>Creates an uninitialized instance for EF Core materialization.</summary>
    public Outfit()
    {
    }

    /// <summary>Gets or sets the primary key.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the owning user id.</summary>
    public Guid UserId { get; set; }

    /// <summary>Gets or sets the owning user.</summary>
    public User? User { get; set; }

    /// <summary>Gets or sets the optional user-facing title.</summary>
    public string? Title { get; set; }

    /// <summary>Gets or sets how the outfit was produced.</summary>
    public OutfitSource Source { get; set; } = OutfitSource.Manual;

    /// <summary>Gets or sets the occasion the outfit targets.</summary>
    public OccasionCode Occasion { get; set; } = OccasionCode.Casual;

    /// <summary>Gets or sets the season the outfit targets.</summary>
    public SeasonCode Season { get; set; } = SeasonCode.AllSeason;

    /// <summary>Gets or sets the city the weather snapshot belongs to, if any.</summary>
    public string? WeatherCityId { get; set; }

    /// <summary>Gets or sets the forecast date the snapshot belongs to, if any.</summary>
    public DateOnly? WeatherDate { get; set; }

    /// <summary>Gets or sets the snapshotted daytime high in Celsius, if any.</summary>
    public double? WeatherTempMaxC { get; set; }

    /// <summary>Gets or sets the snapshotted language-neutral condition code, if any.</summary>
    public string? WeatherCondition { get; set; }

    /// <summary>Gets or sets the soft-delete flag.</summary>
    public bool IsDeleted { get; set; }

    /// <summary>Gets or sets the creation timestamp (UTC).</summary>
    public DateTimeOffset CreatedAtUtc { get; set; }

    /// <summary>Gets or sets the outfit's items with their slots.</summary>
    public List<OutfitItem> Items { get; set; } = new List<OutfitItem>();
}
