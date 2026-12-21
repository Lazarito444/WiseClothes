
namespace WiseClothes.Application;

/// <summary>Publish an outfit to the community feed.</summary>
/// <param name="OutfitId">Outfit to publish.</param>
/// <param name="Caption">Optional caption.</param>
public sealed record PublishPostRequest(Guid OutfitId, string? Caption = null);
