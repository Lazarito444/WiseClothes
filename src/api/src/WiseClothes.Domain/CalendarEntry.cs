namespace WiseClothes.Domain;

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
