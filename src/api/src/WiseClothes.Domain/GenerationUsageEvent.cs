namespace WiseClothes.Domain;

/// <summary>
/// Meter event: one generated outfit shown to the user. A 3-outfit
/// generation result records 3 events; editing/swapping a shown outfit and
/// the manual builder record none.
/// </summary>
public sealed class GenerationUsageEvent
{
    /// <summary>Creates an uninitialized instance for EF Core materialization.</summary>
    public GenerationUsageEvent()
    {
    }

    /// <summary>Gets or sets the primary key.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the user id.</summary>
    public Guid UserId { get; set; }

    /// <summary>Gets or sets the generated outfit id.</summary>
    public Guid OutfitId { get; set; }

    /// <summary>Gets or sets when the outfit was shown/counted (UTC).</summary>
    public DateTimeOffset CountedAtUtc { get; set; }
}
