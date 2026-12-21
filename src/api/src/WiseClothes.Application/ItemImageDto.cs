
namespace WiseClothes.Application;

/// <summary>One stored image of a closet item.</summary>
/// <param name="Id">Image id.</param>
/// <param name="Role">original, cutout, or thumbnail.</param>
/// <param name="Url">Authenticated (or community-visible) image URL.</param>
/// <param name="Width">Pixel width, if known.</param>
/// <param name="Height">Pixel height, if known.</param>
public sealed record ItemImageDto(Guid Id, string Role, string Url, int? Width, int? Height);
