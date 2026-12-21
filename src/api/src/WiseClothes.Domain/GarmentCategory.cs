namespace WiseClothes.Domain;

/// <summary>
/// Language-neutral garment category codes. The API returns these codes and
/// each client localizes them (en-US, es-LatAm, pt-BR).
/// </summary>
public enum GarmentCategory
{
    /// <summary>Upper-body garments such as shirts and blouses.</summary>
    Top,

    /// <summary>Lower-body garments such as trousers and skirts.</summary>
    Bottom,

    /// <summary>Mid layers such as cardigans and hoodies.</summary>
    Layer,

    /// <summary>Outer shells such as jackets and coats.</summary>
    Outerwear,

    /// <summary>Shoes and other footwear.</summary>
    Footwear,

    /// <summary>One-piece garments such as dresses and jumpsuits.</summary>
    Dress,

    /// <summary>Accessories such as hats, belts, and bags.</summary>
    Accessory,
}
