namespace WiseClothes.Domain;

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
