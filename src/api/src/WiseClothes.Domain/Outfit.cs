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

/// <summary>One item's membership in an outfit, with its garment slot.</summary>
public sealed class OutfitItem
{
    /// <summary>Creates an uninitialized instance for EF Core materialization.</summary>
    public OutfitItem()
    {
    }

    /// <summary>Gets or sets the primary key.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the owning outfit id.</summary>
    public Guid OutfitId { get; set; }

    /// <summary>Gets or sets the owning outfit.</summary>
    public Outfit? Outfit { get; set; }

    /// <summary>Gets or sets the closet item id.</summary>
    public Guid ClosetItemId { get; set; }

    /// <summary>Gets or sets the closet item.</summary>
    public ClosetItem? ClosetItem { get; set; }

    /// <summary>Gets or sets the garment slot this item fills.</summary>
    public GarmentCategory Slot { get; set; }

    /// <summary>Gets or sets display ordering within the outfit.</summary>
    public int SortOrder { get; set; }
}

/// <summary>
/// One day's planned or worn outfit in the in-app calendar (the only
/// calendar in v1; no external sync). Weather is snapshotted at write time.
/// </summary>
public sealed class CalendarEntry
{
    /// <summary>Creates an uninitialized instance for EF Core materialization.</summary>
    public CalendarEntry()
    {
    }

    /// <summary>Gets or sets the primary key.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the owning user id.</summary>
    public Guid UserId { get; set; }

    /// <summary>Gets or sets the outfit id.</summary>
    public Guid OutfitId { get; set; }

    /// <summary>Gets or sets the outfit.</summary>
    public Outfit? Outfit { get; set; }

    /// <summary>Gets or sets the calendar date (user-local date).</summary>
    public DateOnly Date { get; set; }

    /// <summary>Gets or sets planned vs worn.</summary>
    public CalendarEntryKind Kind { get; set; } = CalendarEntryKind.Planned;

    /// <summary>Gets or sets free-form notes for the day.</summary>
    public string? Notes { get; set; }

    /// <summary>Gets or sets the weather city id used for the snapshot, if any.</summary>
    public string? WeatherCityId { get; set; }

    /// <summary>Gets or sets the snapshotted daytime high in Celsius, if any.</summary>
    public double? WeatherTempMaxC { get; set; }

    /// <summary>Gets or sets the snapshotted language-neutral condition code, if any.</summary>
    public string? WeatherCondition { get; set; }

    /// <summary>Gets or sets when the weather snapshot was taken (UTC), if any.</summary>
    public DateTimeOffset? WeatherSnapshotAtUtc { get; set; }

    /// <summary>Gets or sets the creation timestamp (UTC).</summary>
    public DateTimeOffset CreatedAtUtc { get; set; }
}
