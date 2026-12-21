
namespace WiseClothes.Application;

/// <summary>Processed image payloads produced while tagging a scan.</summary>
/// <param name="OriginalJpeg">Resized original photo (JPEG).</param>
/// <param name="CutoutPng">Background-removed cutout (PNG with transparency).</param>
/// <param name="ThumbnailJpeg">Small thumbnail (JPEG).</param>
/// <param name="Width">Original pixel width.</param>
/// <param name="Height">Original pixel height.</param>
public sealed record ProcessedImages(byte[] OriginalJpeg, byte[] CutoutPng, byte[] ThumbnailJpeg, int Width, int Height);
