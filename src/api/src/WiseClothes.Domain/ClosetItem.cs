namespace WiseClothes.Domain;

/// <summary>
/// One garment in a user's private digital closet. Closets are private by
/// default; only published community outfits expose an item's cutout.
/// Fields hold the user-confirmed tags; AI suggestions live on the scan job
/// until confirmed and are mirrored here with
/// <see cref="HasUnconfirmedTags"/> set.
/// </summary>
public sealed class ClosetItem
{
    /// <summary>Creates an uninitialized instance for EF Core materialization.</summary>
    public ClosetItem()
    {
    }

    /// <summary>Gets or sets the primary key.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the owning user id.</summary>
    public Guid UserId { get; set; }

    /// <summary>Gets or sets the owning user.</summary>
    public User? User { get; set; }

    /// <summary>Gets or sets the garment category.</summary>
    public GarmentCategory Category { get; set; }

    /// <summary>Gets or sets the dominant color.</summary>
    public ColorCode Color { get; set; } = ColorCode.Unknown;

    /// <summary>Gets or sets the pattern.</summary>
    public PatternCode Pattern { get; set; } = PatternCode.Unknown;

    /// <summary>Gets or sets the season.</summary>
    public SeasonCode Season { get; set; } = SeasonCode.AllSeason;

    /// <summary>
    /// Gets or sets occasion codes joined by commas (e.g. "Casual,Work").
    /// Stored as text so the mapping is identical on Postgres and SQLite.
    /// </summary>
    public string Occasions { get; set; } = nameof(OccasionCode.Casual);

    /// <summary>Gets or sets the fit attribute.</summary>
    public FitCode Fit { get; set; } = FitCode.Unknown;

    /// <summary>Gets or sets the size label exactly as worn (e.g. "M", "32").</summary>
    public string? SizeLabel { get; set; }

    /// <summary>Gets or sets the size system the label belongs to.</summary>
    public SizeSystem SizeSystem { get; set; } = SizeSystem.US;

    /// <summary>Gets or sets the optional brand.</summary>
    public string? Brand { get; set; }

    /// <summary>Gets or sets free-form user notes.</summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Gets or sets whether the current tags are unconfirmed AI suggestions
    /// awaiting the fast confirm/correct step.
    /// </summary>
    public bool HasUnconfirmedTags { get; set; }

    /// <summary>Gets or sets the soft-delete flag (removed from the closet count).</summary>
    public bool IsDeleted { get; set; }

    /// <summary>Gets or sets the creation timestamp (UTC).</summary>
    public DateTimeOffset CreatedAtUtc { get; set; }

    /// <summary>Gets or sets the item's images (original, cutout, thumbnail).</summary>
    public List<ItemImage> Images { get; set; } = new List<ItemImage>();

    /// <summary>Parses <see cref="Occasions"/> into typed codes.</summary>
    /// <returns>The occasion codes, never null.</returns>
    public List<OccasionCode> GetOccasions()
    {
        List<OccasionCode> result = new List<OccasionCode>();
        foreach (string part in Occasions.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (Enum.TryParse<OccasionCode>(part, ignoreCase: true, out OccasionCode parsed))
            {
                result.Add(parsed);
            }
        }

        return result;
    }

    /// <summary>Stores occasion codes in the comma-joined text form.</summary>
    /// <param name="occasions">Occasion codes; empty means Casual.</param>
    public void SetOccasions(IEnumerable<OccasionCode> occasions)
    {
        List<OccasionCode> distinct = occasions.Distinct().ToList();
        Occasions = distinct.Count == 0
            ? nameof(OccasionCode.Casual)
            : string.Join(",", distinct.Select(o => o.ToString()));
    }
}

/// <summary>An image file belonging to a closet item, kept in object storage.</summary>
public sealed class ItemImage
{
    /// <summary>Creates an uninitialized instance for EF Core materialization.</summary>
    public ItemImage()
    {
    }

    /// <summary>Gets or sets the primary key.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the owning item id.</summary>
    public Guid ClosetItemId { get; set; }

    /// <summary>Gets or sets the owning item.</summary>
    public ClosetItem? ClosetItem { get; set; }

    /// <summary>Gets or sets the image role.</summary>
    public ItemImageRole Role { get; set; }

    /// <summary>Gets or sets the object-storage key (relative path).</summary>
    public string StorageKey { get; set; } = string.Empty;

    /// <summary>Gets or sets the MIME content type.</summary>
    public string ContentType { get; set; } = "image/jpeg";

    /// <summary>Gets or sets the pixel width, if known.</summary>
    public int? Width { get; set; }

    /// <summary>Gets or sets the pixel height, if known.</summary>
    public int? Height { get; set; }
}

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
