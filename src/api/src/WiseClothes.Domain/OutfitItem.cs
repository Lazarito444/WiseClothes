namespace WiseClothes.Domain;

/// <summary>One item's membership in an outfit, with its garment slot.</summary>
public sealed class OutfitItem
{
    /// <summary>Creates an uninitialized instance for EF Core materialization.</summary>
    public OutfitItem()
    {
    }

    /// <summary>Gets or sets the primary key.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the owning outfit id.</summary>
    public Guid OutfitId { get; set; }

    /// <summary>Gets or sets the owning outfit.</summary>
    public Outfit? Outfit { get; set; }

    /// <summary>Gets or sets the closet item id.</summary>
    public Guid ClosetItemId { get; set; }

    /// <summary>Gets or sets the closet item.</summary>
    public ClosetItem? ClosetItem { get; set; }

    /// <summary>Gets or sets the garment slot this item fills.</summary>
    public GarmentCategory Slot { get; set; }

    /// <summary>Gets or sets display ordering within the outfit.</summary>
    public int SortOrder { get; set; }
}
