namespace WiseClothes.Domain;

/// <summary>
/// Meter event: one successfully tagged scan. Rejected/blurry photos that
/// need a retake are never recorded, so they stay free. Windows are computed
/// in the user's local time zone at query time.
/// </summary>
public sealed class ScanUsageEvent
{
    /// <summary>Creates an uninitialized instance for EF Core materialization.</summary>
    public ScanUsageEvent()
    {
    }

    /// <summary>Gets or sets the primary key.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the user id.</summary>
    public Guid UserId { get; set; }

    /// <summary>Gets or sets the closet item produced by the scan, if any.</summary>
    public Guid? ClosetItemId { get; set; }

    /// <summary>Gets or sets when the scan was counted (UTC).</summary>
    public DateTimeOffset CountedAtUtc { get; set; }
}
