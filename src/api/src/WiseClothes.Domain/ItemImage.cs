namespace WiseClothes.Domain;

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
