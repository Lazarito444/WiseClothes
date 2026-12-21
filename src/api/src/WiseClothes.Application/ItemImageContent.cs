
namespace WiseClothes.Application;

/// <summary>An opened item image ready to stream to the client.</summary>
/// <param name="Content">Image stream (caller disposes).</param>
/// <param name="ContentType">MIME content type.</param>
public sealed record ItemImageContent(Stream Content, string ContentType);
