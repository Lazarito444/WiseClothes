namespace WiseClothes.Domain;

/// <summary>
/// A published outfit in the community feed (invite beta, light and mostly
/// read-only social in v1: no comments or DMs). Published posts expose only
/// item cutouts/flat-lays, never photos of the user's room.
/// </summary>
public sealed class CommunityPost
{
    /// <summary>Creates an uninitialized instance for EF Core materialization.</summary>
    public CommunityPost()
    {
    }

    /// <summary>Gets or sets the primary key.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the publishing user id.</summary>
    public Guid UserId { get; set; }

    /// <summary>Gets or sets the publishing user.</summary>
    public User? User { get; set; }

    /// <summary>Gets or sets the published outfit id.</summary>
    public Guid OutfitId { get; set; }

    /// <summary>Gets or sets the published outfit.</summary>
    public Outfit? Outfit { get; set; }

    /// <summary>Gets or sets the optional caption.</summary>
    public string? Caption { get; set; }

    /// <summary>Gets or sets whether the post is visible in the feed.</summary>
    public bool IsPublished { get; set; } = true;

    /// <summary>Gets or sets the publication timestamp (UTC).</summary>
    public DateTimeOffset CreatedAtUtc { get; set; }
}

/// <summary>A user's bookmark of a community post (unique per user+post).</summary>
public sealed class CommunitySave
{
    /// <summary>Creates an uninitialized instance for EF Core materialization.</summary>
    public CommunitySave()
    {
    }

    /// <summary>Gets or sets the primary key.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the saving user id.</summary>
    public Guid UserId { get; set; }

    /// <summary>Gets or sets the saved post id.</summary>
    public Guid CommunityPostId { get; set; }

    /// <summary>Gets or sets the saved post.</summary>
    public CommunityPost? CommunityPost { get; set; }

    /// <summary>Gets or sets the save timestamp (UTC).</summary>
    public DateTimeOffset CreatedAtUtc { get; set; }
}

/// <summary>A user's like of a community post (unique per user+post).</summary>
public sealed class CommunityLike
{
    /// <summary>Creates an uninitialized instance for EF Core materialization.</summary>
    public CommunityLike()
    {
    }

    /// <summary>Gets or sets the primary key.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the liking user id.</summary>
    public Guid UserId { get; set; }

    /// <summary>Gets or sets the liked post id.</summary>
    public Guid CommunityPostId { get; set; }

    /// <summary>Gets or sets the liked post.</summary>
    public CommunityPost? CommunityPost { get; set; }

    /// <summary>Gets or sets the like timestamp (UTC).</summary>
    public DateTimeOffset CreatedAtUtc { get; set; }
}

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
