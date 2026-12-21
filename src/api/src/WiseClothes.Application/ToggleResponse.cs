
namespace WiseClothes.Application;

/// <summary>Like/save toggle result.</summary>
/// <param name="Active">Whether the like/save is now active.</param>
/// <param name="Count">Total like (or save) count for the post.</param>
public sealed record ToggleResponse(bool Active, int Count);
