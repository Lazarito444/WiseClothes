using System.Net;
using SkiaSharp;
using WiseClothes.Application;
using WiseClothes.Domain;
using WiseClothes.Infrastructure;

namespace WiseClothes.UnitTests;

/// <summary>Ollama adapters: valid model output is used, invalid output falls back.</summary>
public sealed class OllamaAdapterTests
{
    private static readonly AiSettings Settings = new AiSettings("Ollama", "http://localhost:11434", "text-model", "vision-model");

    /// <summary>A valid model reply produces the model's plan, not the rule fallback.</summary>
    [Fact]
    public async Task GeneratorUsesValidModelOutput()
    {
        ClosetItem top = Item(GarmentCategory.Top, ColorCode.White);
        ClosetItem bottom = Item(GarmentCategory.Bottom, ColorCode.Navy);
        ClosetItem shoes = Item(GarmentCategory.Footwear, ColorCode.Black);
        string modelOutput = "{\"outfits\":[{\"items\":["
            + "{\"closetItemId\":\"" + top.Id + "\",\"slot\":\"Top\"},"
            + "{\"closetItemId\":\"" + bottom.Id + "\",\"slot\":\"Bottom\"},"
            + "{\"closetItemId\":\"" + shoes.Id + "\",\"slot\":\"Footwear\"}]}]}";
        StubHttpMessageHandler handler = new StubHttpMessageHandler(modelOutput);
        OllamaClient client = new OllamaClient(new HttpClient(handler), Settings);
        OllamaOutfitGenerator generator = new OllamaOutfitGenerator(new RuleOutfitGenerator(), client, Settings);

        IReadOnlyList<GeneratedOutfitPlan> plans = await generator.GenerateAsync(
            new[] { top, bottom, shoes },
            new OutfitGenerationRequest(OccasionCode.Casual, SeasonCode.AllSeason, 22, "clear", 1),
            Guid.NewGuid());

        Assert.Single(plans);
        Assert.Equal(3, plans[0].Selections.Count);
        Assert.Contains("text-model", handler.LastRequestBody ?? string.Empty);
    }

    /// <summary>Hallucinated ids or a provider error fall back to the rule generator.</summary>
    [Fact]
    public async Task GeneratorFallsBackOnInvalidOutput()
    {
        ClosetItem top = Item(GarmentCategory.Top, ColorCode.White);
        ClosetItem bottom = Item(GarmentCategory.Bottom, ColorCode.Navy);
        ClosetItem shoes = Item(GarmentCategory.Footwear, ColorCode.Black);
        string hallucinated = "{\"outfits\":[{\"items\":["
            + "{\"closetItemId\":\"" + Guid.NewGuid() + "\",\"slot\":\"Top\"}]}]}";

        foreach (StubHttpMessageHandler handler in new[]
        {
            new StubHttpMessageHandler(hallucinated),
            new StubHttpMessageHandler(string.Empty, HttpStatusCode.InternalServerError),
            new StubHttpMessageHandler("not json at all"),
        })
        {
            OllamaClient client = new OllamaClient(new HttpClient(handler), Settings);
            OllamaOutfitGenerator generator = new OllamaOutfitGenerator(new RuleOutfitGenerator(), client, Settings);
            IReadOnlyList<GeneratedOutfitPlan> plans = await generator.GenerateAsync(
                new[] { top, bottom, shoes },
                new OutfitGenerationRequest(OccasionCode.Casual, SeasonCode.AllSeason, 22, "clear", 1),
                Guid.NewGuid());
            Assert.Single(plans);
            Assert.All(plans[0].Selections, s => Assert.Contains(new[] { top.Id, bottom.Id, shoes.Id }, id => id == s.ClosetItemId));
        }
    }

    /// <summary>The vision model refines heuristic tags while keeping its processed images.</summary>
    [Fact]
    public async Task TaggingUsesVisionModelOverHeuristic()
    {
        StubHttpMessageHandler handler = new StubHttpMessageHandler(
            "{\"category\":\"Dress\",\"color\":\"Red\",\"pattern\":\"Floral\",\"season\":\"Summer\",\"occasion\":\"Evening\"}");
        OllamaClient client = new OllamaClient(new HttpClient(handler), Settings);
        OllamaAiTaggingService service = new OllamaAiTaggingService(new HeuristicAiTaggingService(), client, Settings);

        using (MemoryStream stream = new MemoryStream(GarmentPng()))
        {
            AiTaggingResult result = await service.AnalyzeAsync(stream);
            Assert.True(result.Success, result.ErrorCode);
            Assert.Equal(GarmentCategory.Dress, result.Category);
            Assert.Equal(ColorCode.Red, result.Color);
            Assert.Equal(OccasionCode.Evening, result.Occasion);
            Assert.NotNull(result.Images);
        }
    }

    /// <summary>A failed vision call keeps the heuristic tags.</summary>
    [Fact]
    public async Task TaggingFallsBackWhenModelFails()
    {
        StubHttpMessageHandler handler = new StubHttpMessageHandler("garbage", HttpStatusCode.ServiceUnavailable);
        OllamaClient client = new OllamaClient(new HttpClient(handler), Settings);
        OllamaAiTaggingService service = new OllamaAiTaggingService(new HeuristicAiTaggingService(), client, Settings);

        using (MemoryStream stream = new MemoryStream(GarmentPng()))
        {
            AiTaggingResult result = await service.AnalyzeAsync(stream);
            Assert.True(result.Success, result.ErrorCode);
            Assert.Equal(GarmentCategory.Top, result.Category);
            Assert.Equal(ColorCode.Blue, result.Color);
        }
    }

    private static ClosetItem Item(GarmentCategory category, ColorCode color)
    {
        ClosetItem item = new ClosetItem
        {
            Id = Guid.NewGuid(),
            Category = category,
            Color = color,
            Season = SeasonCode.AllSeason,
        };
        item.SetOccasions(new[] { OccasionCode.Casual });
        return item;
    }

    private static byte[] GarmentPng()
    {
        using (SKBitmap bitmap = new SKBitmap(400, 400))
        using (SKCanvas canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.White);
            using (SKPaint paint = new SKPaint { Color = new SKColor(30, 80, 200) })
            {
                canvas.DrawRect(new SKRect(90, 90, 310, 310), paint);
            }

            using (SKData data = bitmap.Encode(SKEncodedImageFormat.Png, 100))
            {
                return data.ToArray();
            }
        }
    }
}
