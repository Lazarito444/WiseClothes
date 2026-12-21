namespace WiseClothes.Domain;

/// <summary>Image roles stored per closet item.</summary>
public enum ItemImageRole
{
    /// <summary>The user's original photo.</summary>
    Original,

    /// <summary>The background-removed cutout used in outfits and community.</summary>
    Cutout,

    /// <summary>A small thumbnail derived from the original.</summary>
    Thumbnail,
}
