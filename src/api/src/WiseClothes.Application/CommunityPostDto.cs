
namespace WiseClothes.Application;

/// <summary>A community feed post (cutouts only, never room photos).</summary>
/// <param name="Id">Post id.</param>
/// <param name="AuthorUserId">Author id.</param>
/// <param name="AuthorDisplayName">Author display name.</param>
/// <param name="Caption">Caption, if any.</param>
/// <param name="Outfit">Published outfit with cutout URLs.</param>
/// <param name="LikeCount">Like count.</param>
public sealed record CommunityPostDto(
    Guid Id,
    Guid AuthorUserId,
    string AuthorDisplayName,
    string? Caption,
    OutfitDto Outfit,
    int LikeCount);
