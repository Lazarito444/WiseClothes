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
