using SkiaSharp;
using WiseClothes.Application;
using WiseClothes.Domain;

namespace WiseClothes.Infrastructure;

/// <summary>
/// Heuristic stand-in for a real AI tagging provider (ADR-0002), built on
/// SkiaSharp. It validates and processes the photo and estimates tags so
/// the confirm/correct flow works end to end today: corrupt input fails as
/// <c>invalid_image</c>, tiny images as <c>image_too_small</c>, and very
/// blurry photos as <c>image_too_blurry</c> (all retakes are free). Dominant
/// color is estimated from sampled pixels; the cutout floods transparency
/// inward from the border background color. A production ML provider
/// replaces this adapter behind <see cref="IAiTaggingService"/>.
/// </summary>
public sealed class HeuristicAiTaggingService : IAiTaggingService
{
    private const int MaxDimension = 1024;
    private const int ThumbDimension = 256;

    /// <summary>Analyzes one uploaded photo.</summary>
    /// <param name="image">Raw image stream.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The tagging result.</returns>
    public Task<AiTaggingResult> AnalyzeAsync(Stream image, CancellationToken cancellationToken = default)
    {
        SKBitmap? source = SKBitmap.Decode(image);
        if (source is null)
        {
            return Task.FromResult(Failure("invalid_image"));
        }

        using (source)
        {
            if (source.Width < 64 || source.Height < 64)
            {
                return Task.FromResult(Failure("image_too_small"));
            }

            if (IsBlurry(source))
            {
                return Task.FromResult(Failure("image_too_blurry"));
            }

            ProcessedImages processed = Process(source);
            (ColorCode color, double colorShare) = DominantColor(source);
            PatternCode pattern = EstimatePattern(source);
            GarmentCategory category = EstimateCategory(source);
            SeasonCode season = EstimateSeason(source);
            OccasionCode occasion = EstimateOccasion(source);
            double confidence = Math.Min(0.65, 0.25 + (colorShare * 0.35));

            AiTaggingResult result = new AiTaggingResult(
                true,
                null,
                category,
                color,
                pattern,
                season,
                occasion,
                confidence,
                processed);
            return Task.FromResult(result);
        }
    }

    private static AiTaggingResult Failure(string code) => new AiTaggingResult(
        false,
        code,
        GarmentCategory.Top,
        ColorCode.Unknown,
        PatternCode.Unknown,
        SeasonCode.AllSeason,
        OccasionCode.Casual,
        0,
        null);

    private static ProcessedImages Process(SKBitmap source)
    {
        using (SKBitmap resized = ResizeTo(source, MaxDimension))
        {
            byte[] originalJpeg = Encode(resized, SKEncodedImageFormat.Jpeg, 88);
            using (SKBitmap cutout = MakeCutout(resized))
            {
                byte[] cutoutPng = Encode(cutout, SKEncodedImageFormat.Png, 100);
                using (SKBitmap thumb = ResizeTo(resized, ThumbDimension))
                {
                    byte[] thumbJpeg = Encode(thumb, SKEncodedImageFormat.Jpeg, 82);
                    return new ProcessedImages(originalJpeg, cutoutPng, thumbJpeg, resized.Width, resized.Height);
                }
            }
        }
    }

    private static byte[] Encode(SKBitmap bitmap, SKEncodedImageFormat format, int quality)
    {
        using (SKData data = bitmap.Encode(format, quality))
        {
            return data.ToArray();
        }
    }

    private static SKBitmap ResizeTo(SKBitmap source, int maxDimension)
    {
        (int newWidth, int newHeight) = FitSize(source.Width, source.Height, maxDimension);
        if (newWidth == source.Width && newHeight == source.Height)
        {
            return source.Copy();
        }

        SKBitmap? resized = source.Resize(new SKSizeI(newWidth, newHeight), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        return resized ?? source.Copy();
    }

    private static (int Width, int Height) FitSize(int width, int height, int max)
    {
        if (width <= max && height <= max)
        {
            return (width, height);
        }

        double scale = Math.Min((double)max / width, (double)max / height);
        int newWidth = Math.Max(1, (int)Math.Round(width * scale));
        int newHeight = Math.Max(1, (int)Math.Round(height * scale));
        return (newWidth, newHeight);
    }

    private static SKBitmap MakeCutout(SKBitmap source)
    {
        SKBitmap cutout = source.Copy();
        int width = cutout.Width;
        int height = cutout.Height;
        (double br, double bg, double bb) = BorderAverage(cutout);
        bool[] visited = new bool[width * height];
        List<int> stack = new List<int>();
        for (int x = 0; x < width; x++)
        {
            stack.Add(x);
            stack.Add(((height - 1) * width) + x);
        }

        for (int y = 0; y < height; y++)
        {
            stack.Add(y * width);
            stack.Add((y * width) + (width - 1));
        }

        while (stack.Count > 0)
        {
            int last = stack.Count - 1;
            int index = stack[last];
            stack.RemoveAt(last);
            if (visited[index])
            {
                continue;
            }

            int x = index % width;
            int y = index / width;
            SKColor pixel = cutout.GetPixel(x, y);
            if (ColorDistance(pixel, br, bg, bb) > 42)
            {
                continue;
            }

            visited[index] = true;
            cutout.SetPixel(x, y, new SKColor(pixel.Red, pixel.Green, pixel.Blue, 0));
            if (x > 0)
            {
                stack.Add(index - 1);
            }

            if (x < width - 1)
            {
                stack.Add(index + 1);
            }

            if (y > 0)
            {
                stack.Add(index - width);
            }

            if (y < height - 1)
            {
                stack.Add(index + width);
            }
        }

        return cutout;
    }

    private static (double R, double G, double B) BorderAverage(SKBitmap image)
    {
        double r = 0, g = 0, b = 0;
        int count = 0;
        int step = Math.Max(1, Math.Min(image.Width, image.Height) / 16);
        for (int x = 0; x < image.Width; x += step)
        {
            foreach (int y in new[] { 0, image.Height - 1 })
            {
                SKColor p = image.GetPixel(x, y);
                r += p.Red; g += p.Green; b += p.Blue; count++;
            }
        }

        for (int y = 0; y < image.Height; y += step)
        {
            foreach (int x in new[] { 0, image.Width - 1 })
            {
                SKColor p = image.GetPixel(x, y);
                r += p.Red; g += p.Green; b += p.Blue; count++;
            }
        }

        if (count == 0)
        {
            return (255, 255, 255);
        }

        return (r / count, g / count, b / count);
    }

    private static double ColorDistance(SKColor pixel, double r, double g, double b)
    {
        double dr = pixel.Red - r;
        double dg = pixel.Green - g;
        double db = pixel.Blue - b;
        return Math.Sqrt((dr * dr) + (dg * dg) + (db * db));
    }

    private static bool IsBlurry(SKBitmap source)
    {
        using (SKBitmap gray = ResizeTo(source, 128))
        {
            int width = gray.Width;
            int height = gray.Height;
            if (width < 3 || height < 3)
            {
                return false;
            }

            byte[] pixels = new byte[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    SKColor p = gray.GetPixel(x, y);
                    pixels[(y * width) + x] = (byte)(((p.Red * 299) + (p.Green * 587) + (p.Blue * 114)) / 1000);
                }
            }

            double sum = 0;
            double sumSquares = 0;
            int count = 0;
            for (int y = 1; y < height - 1; y++)
            {
                for (int x = 1; x < width - 1; x++)
                {
                    int center = pixels[(y * width) + x];
                    int neighbors = pixels[((y - 1) * width) + x] + pixels[((y + 1) * width) + x]
                        + pixels[(y * width) + (x - 1)] + pixels[(y * width) + (x + 1)];
                    double laplacian = (4 * center) - neighbors;
                    sum += laplacian;
                    sumSquares += laplacian * laplacian;
                    count++;
                }
            }

            if (count == 0)
            {
                return false;
            }

            double mean = sum / count;
            double variance = (sumSquares / count) - (mean * mean);
            return variance < 2.5;
        }
    }

    private static (ColorCode Color, double Share) DominantColor(SKBitmap source)
    {
        using (SKBitmap sample = ResizeTo(source, 48))
        {
            (double br, double bg, double bb) = BorderAverage(sample);
            Dictionary<ColorCode, int> counts = new Dictionary<ColorCode, int>();
            int total = 0;
            for (int y = 0; y < sample.Height; y++)
            {
                for (int x = 0; x < sample.Width; x++)
                {
                    SKColor pixel = sample.GetPixel(x, y);
                    if (ColorDistance(pixel, br, bg, bb) < 42)
                    {
                        continue;
                    }

                    ColorCode code = ClassifyPixel(pixel);
                    counts[code] = counts.TryGetValue(code, out int existing) ? existing + 1 : 1;
                    total++;
                }
            }

            if (total == 0)
            {
                return (ColorCode.Unknown, 0);
            }

            KeyValuePair<ColorCode, int> best = counts.OrderByDescending(kv => kv.Value).First();
            double share = (double)best.Value / total;
            if (share < 0.35 && counts.Count > 2)
            {
                return (ColorCode.Multicolor, share);
            }

            return (best.Key, share);
        }
    }

    private static ColorCode ClassifyPixel(SKColor pixel)
    {
        double r = pixel.Red / 255.0;
        double g = pixel.Green / 255.0;
        double b = pixel.Blue / 255.0;
        double max = Math.Max(r, Math.Max(g, b));
        double min = Math.Min(r, Math.Min(g, b));
        double lightness = (max + min) / 2.0;
        double delta = max - min;
        double saturation = delta == 0 ? 0 : delta / (1 - Math.Abs((2 * lightness) - 1));
        double hue = 0;
        if (delta != 0)
        {
            if (max == r)
            {
                hue = 60 * (((g - b) / delta) % 6);
            }
            else if (max == g)
            {
                hue = 60 * (((b - r) / delta) + 2);
            }
            else
            {
                hue = 60 * (((r - g) / delta) + 4);
            }
        }

        if (hue < 0)
        {
            hue += 360;
        }

        if (saturation < 0.14)
        {
            if (lightness < 0.14)
            {
                return ColorCode.Black;
            }

            if (lightness > 0.86)
            {
                return ColorCode.White;
            }

            return ColorCode.Gray;
        }

        if (hue >= 18 && hue < 62 && saturation < 0.42 && lightness >= 0.52 && lightness < 0.86)
        {
            return ColorCode.Beige;
        }

        if ((hue < 42 || hue >= 330) && lightness < 0.42 && saturation >= 0.18)
        {
            return ColorCode.Brown;
        }

        if (hue < 15 || hue >= 345)
        {
            return ColorCode.Red;
        }

        if (hue < 45)
        {
            return ColorCode.Orange;
        }

        if (hue < 75)
        {
            return ColorCode.Yellow;
        }

        if (hue < 165)
        {
            return ColorCode.Green;
        }

        if (hue < 205)
        {
            return ColorCode.Blue;
        }

        if (hue < 258)
        {
            return lightness < 0.38 ? ColorCode.Navy : ColorCode.Blue;
        }

        if (hue < 300)
        {
            return ColorCode.Purple;
        }

        return ColorCode.Pink;
    }

    private static PatternCode EstimatePattern(SKBitmap source)
    {
        using (SKBitmap sample = ResizeTo(source, 96))
        {
            List<double> values = new List<double>();
            for (int y = 0; y < sample.Height; y++)
            {
                for (int x = 0; x < sample.Width; x++)
                {
                    SKColor p = sample.GetPixel(x, y);
                    values.Add(((p.Red * 299) + (p.Green * 587) + (p.Blue * 114)) / 1000.0);
                }
            }

            double mean = values.Average();
            double variance = values.Average(v => (v - mean) * (v - mean));
            if (variance > 2600)
            {
                return PatternCode.Graphic;
            }

            if (variance > 1400)
            {
                return PatternCode.Abstract;
            }

            return PatternCode.Solid;
        }
    }

    private static GarmentCategory EstimateCategory(SKBitmap source)
    {
        // Very low-confidence heuristic from the foreground aspect ratio;
        // the confirm/correct step is where category is really decided.
        double aspect = (double)source.Width / Math.Max(1, source.Height);
        if (aspect > 2.4)
        {
            return GarmentCategory.Footwear;
        }

        if (aspect < 0.55)
        {
            return GarmentCategory.Bottom;
        }

        return GarmentCategory.Top;
    }

    private static SeasonCode EstimateSeason(SKBitmap source)
    {
        double lightness = AverageLightness(source);
        if (lightness > 0.68)
        {
            return SeasonCode.Summer;
        }

        if (lightness < 0.28)
        {
            return SeasonCode.Winter;
        }

        return SeasonCode.AllSeason;
    }

    private static OccasionCode EstimateOccasion(SKBitmap source)
    {
        double lightness = AverageLightness(source);
        return lightness < 0.4 ? OccasionCode.Work : OccasionCode.Casual;
    }

    private static double AverageLightness(SKBitmap source)
    {
        using (SKBitmap sample = ResizeTo(source, 32))
        {
            double total = 0;
            int count = 0;
            for (int y = 0; y < sample.Height; y++)
            {
                for (int x = 0; x < sample.Width; x++)
                {
                    SKColor p = sample.GetPixel(x, y);
                    total += ((Math.Max(p.Red, Math.Max(p.Green, p.Blue)) + Math.Min(p.Red, Math.Min(p.Green, p.Blue))) / 2.0) / 255.0;
                    count++;
                }
            }

            return count == 0 ? 0.5 : total / count;
        }
    }
}
