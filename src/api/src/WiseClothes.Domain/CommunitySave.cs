namespace WiseClothes.Domain;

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
