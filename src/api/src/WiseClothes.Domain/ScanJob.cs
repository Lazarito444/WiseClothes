namespace WiseClothes.Domain;

/// <summary>
/// An asynchronous scan job. Persisting jobs in the database doubles as the
/// v1 queue: a hosted service polls for Pending rows (see ADR-0002).
/// </summary>
public sealed class ScanJob
{
    /// <summary>Creates an uninitialized instance for EF Core materialization.</summary>
    public ScanJob()
    {
    }

    /// <summary>Gets or sets the primary key.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the owning user id.</summary>
    public Guid UserId { get; set; }

    /// <summary>Gets or sets the closet item created for this scan, if any.</summary>
    public Guid? ClosetItemId { get; set; }

    /// <summary>Gets or sets the current lifecycle status.</summary>
    public ScanStatus Status { get; set; } = ScanStatus.Pending;

    /// <summary>
    /// Gets or sets the language-neutral retake/error code when the scan did
    /// not tag successfully (e.g. image_too_blurry). Clients localize it.
    /// </summary>
    public string? ErrorCode { get; set; }

    /// <summary>Gets or sets the processing attempt count.</summary>
    public int Attempts { get; set; }

    /// <summary>Gets or sets the creation timestamp (UTC).</summary>
    public DateTimeOffset CreatedAtUtc { get; set; }

    /// <summary>Gets or sets the completion timestamp (UTC), if finished.</summary>
    public DateTimeOffset? CompletedAtUtc { get; set; }
}
