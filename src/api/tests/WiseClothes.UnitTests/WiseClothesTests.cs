using System.Security.Cryptography;
using System.Text;
using SkiaSharp;
using WiseClothes.Application;
using WiseClothes.Domain;
using WiseClothes.Infrastructure;

namespace WiseClothes.UnitTests;

/// <summary>Unit tests for meter windows, the outfit generator, auth normalization, and the heuristic AI adapter.</summary>
public sealed class WiseClothesTests
{
    /// <summary>Weekly meter window starts Monday 00:00 in the user's zone.</summary>
    [Fact]
    public void WeekWindowStartsOnLocalMonday()
    {
        TimeZoneInfo zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        DateTimeOffset now = new DateTimeOffset(2026, 1, 7, 15, 0, 0, TimeSpan.Zero);
        (DateTimeOffset start, DateTimeOffset end) = MeterWindows.ForLocalWeek(now, zone);
        Assert.Equal(new DateTimeOffset(2026, 1, 5, 5, 0, 0, TimeSpan.Zero), start);
        Assert.Equal(new DateTimeOffset(2026, 1, 12, 5, 0, 0, TimeSpan.Zero), end);
    }

    /// <summary>Monthly meter window starts on local day 1 at 00:00.</summary>
    [Fact]
    public void MonthWindowStartsOnLocalFirst()
    {
        TimeZoneInfo zone = TimeZoneInfo.FindSystemTimeZoneById("America/Mexico_City");
        DateTimeOffset now = new DateTimeOffset(2026, 3, 31, 2, 0, 0, TimeSpan.Zero);
        (DateTimeOffset start, DateTimeOffset end) = MeterWindows.ForLocalMonth(now, zone);
        Assert.Equal(new DateTimeOffset(2026, 3, 1, 6, 0, 0, TimeSpan.Zero), start);
        Assert.Equal(new DateTimeOffset(2026, 4, 1, 6, 0, 0, TimeSpan.Zero), end);
    }

    /// <summary>Locale normalization maps client locales to the three launch codes.</summary>
    [Theory]
    [InlineData("en-US", "en-US")]
    [InlineData("en", "en-US")]
    [InlineData("es-MX", "es")]
    [InlineData("es-419", "es")]
    [InlineData("pt-BR", "pt-BR")]
    [InlineData("pt-PT", "pt-BR")]
    [InlineData("fr-FR", null)]
    public void LocaleNormalization(string input, string? expected)
    {
        Assert.Equal(expected, AuthService.NormalizeLocale(input));
    }

    /// <summary>Generator builds plans from a complete closet.</summary>
    [Fact]
    public async Task GeneratorUsesTopBottomFootwear()
    {
        List<ClosetItem> items = new List<ClosetItem>
        {
            Item(GarmentCategory.Top, ColorCode.White),
            Item(GarmentCategory.Bottom, ColorCode.Navy),
            Item(GarmentCategory.Footwear, ColorCode.Black),
        };
        RuleOutfitGenerator generator = new RuleOutfitGenerator();
        OutfitGenerationRequest request = new OutfitGenerationRequest(OccasionCode.Casual, SeasonCode.AllSeason, 22, "clear", 1);
        IReadOnlyList<GeneratedOutfitPlan> plans = await generator.GenerateAsync(items, request, Guid.NewGuid());
        Assert.Single(plans);
        Assert.Contains(plans[0].Selections, s => s.Slot == GarmentCategory.Top);
        Assert.Contains(plans[0].Selections, s => s.Slot == GarmentCategory.Footwear);
    }

    /// <summary>Generator returns nothing without footwear.</summary>
    [Fact]
    public async Task GeneratorRequiresFootwear()
    {
        List<ClosetItem> items = new List<ClosetItem>
        {
            Item(GarmentCategory.Top, ColorCode.White),
            Item(GarmentCategory.Bottom, ColorCode.Navy),
        };
        RuleOutfitGenerator generator = new RuleOutfitGenerator();
        OutfitGenerationRequest request = new OutfitGenerationRequest(OccasionCode.Casual, SeasonCode.AllSeason, 22, "clear", 1);
        IReadOnlyList<GeneratedOutfitPlan> plans = await generator.GenerateAsync(items, request, Guid.NewGuid());
        Assert.Empty(plans);
    }

    /// <summary>Generator can build around a dress and ignores unconfirmed items.</summary>
    [Fact]
    public async Task GeneratorSupportsDressAndSkipsUnconfirmed()
    {
        List<ClosetItem> items = new List<ClosetItem>
        {
            Item(GarmentCategory.Dress, ColorCode.Red),
            Item(GarmentCategory.Footwear, ColorCode.Black),
            Item(GarmentCategory.Top, ColorCode.White, unconfirmed: true),
        };
        RuleOutfitGenerator generator = new RuleOutfitGenerator();
        OutfitGenerationRequest request = new OutfitGenerationRequest(OccasionCode.Evening, SeasonCode.Summer, 28, "clear", 1);
        IReadOnlyList<GeneratedOutfitPlan> plans = await generator.GenerateAsync(items, request, Guid.NewGuid());
        Assert.Single(plans);
        Assert.Contains(plans[0].Selections, s => s.Slot == GarmentCategory.Dress);
        Assert.DoesNotContain(plans[0].Selections, s => s.Slot == GarmentCategory.Top);
    }

    /// <summary>Cold wet weather adds layer and outerwear slots.</summary>
    [Fact]
    public void ColdWetWeatherAddsLayers()
    {
        OutfitGenerationRequest request = new OutfitGenerationRequest(OccasionCode.Casual, SeasonCode.Winter, 2, "rain", 1);
        List<GarmentCategory> slots = RuleOutfitGenerator.RequiredSlots(request);
        Assert.Contains(GarmentCategory.Layer, slots);
        Assert.Contains(GarmentCategory.Outerwear, slots);
    }

    /// <summary>The heuristic AI tags a simple garment photo and produces a cutout.</summary>
    [Fact]
    public async Task HeuristicAiTagsGarmentPhoto()
    {
        using (MemoryStream stream = new MemoryStream(GarmentPng()))
        {
            HeuristicAiTaggingService service = new HeuristicAiTaggingService();
            AiTaggingResult result = await service.AnalyzeAsync(stream);
            Assert.True(result.Success, result.ErrorCode);
            Assert.Equal(ColorCode.Blue, result.Color);
            Assert.NotNull(result.Images);
            Assert.True(result.Images!.CutoutPng.Length > 8);
            Assert.Equal(0x89, result.Images.CutoutPng[0]);
            Assert.Equal((byte)'P', result.Images.CutoutPng[1]);
        }
    }

    /// <summary>A completely flat image is rejected as blurry (a free retake).</summary>
    [Fact]
    public async Task HeuristicAiRejectsBlurryPhoto()
    {
        using (SKBitmap bitmap = NewBitmap(400, 400, SKColors.Gray))
        using (MemoryStream stream = new MemoryStream(EncodePng(bitmap)))
        {
            HeuristicAiTaggingService service = new HeuristicAiTaggingService();
            AiTaggingResult result = await service.AnalyzeAsync(stream);
            Assert.False(result.Success);
            Assert.Equal("image_too_blurry", result.ErrorCode);
        }
    }

    /// <summary>Tiny and corrupt images are rejected with retake codes.</summary>
    [Fact]
    public async Task HeuristicAiRejectsTinyAndCorrupt()
    {
        HeuristicAiTaggingService service = new HeuristicAiTaggingService();
        using (SKBitmap bitmap = NewBitmap(32, 32, SKColors.Red))
        using (MemoryStream tiny = new MemoryStream(EncodePng(bitmap)))
        {
            AiTaggingResult tinyResult = await service.AnalyzeAsync(tiny);
            Assert.False(tinyResult.Success);
            Assert.Equal("image_too_small", tinyResult.ErrorCode);
        }

        using (MemoryStream corrupt = new MemoryStream(new byte[] { 1, 2, 3, 4, 5 }))
        {
            AiTaggingResult corruptResult = await service.AnalyzeAsync(corrupt);
            Assert.False(corruptResult.Success);
            Assert.Equal("invalid_image", corruptResult.ErrorCode);
        }
    }

    /// <summary>Stripe webhook mapping: a signed checkout completion maps to the user.</summary>
    [Fact]
    public void StripeWebhookMapsCheckoutCompleted()
    {
        StripeBillingProvider provider = new StripeBillingProvider("sk_test_dummy", "whsec_test_secret", "price_test");
        string userId = Guid.NewGuid().ToString("D");
        string payload = "{\"id\":\"evt_1\",\"object\":\"event\",\"type\":\"checkout.session.completed\",\"data\":{\"object\":{\"id\":\"cs_1\",\"object\":\"checkout.session\",\"mode\":\"subscription\",\"client_reference_id\":\"" + userId + "\",\"customer\":\"cus_123\",\"subscription\":\"sub_123\",\"metadata\":{\"userId\":\"" + userId + "\"}}}}";
        BillingWebhookEvent mapped = provider.ConstructEvent(payload, Sign("whsec_test_secret", payload));
        Assert.Equal(BillingEventKind.CheckoutCompleted, mapped.Kind);
        Assert.Equal(userId, mapped.UserId);
        Assert.Equal("cus_123", mapped.CustomerId);
        Assert.Equal("sub_123", mapped.SubscriptionId);
    }

    /// <summary>Stripe webhook mapping: unknown events are ignored, bad signatures rejected.</summary>
    [Fact]
    public void StripeWebhookRejectsBadSignature()
    {
        StripeBillingProvider provider = new StripeBillingProvider("sk_test_dummy", "whsec_test_secret", "price_test");
        string payload = "{\"id\":\"evt_2\",\"object\":\"event\",\"type\":\"payment_intent.succeeded\",\"data\":{\"object\":{\"id\":\"pi_1\",\"object\":\"payment_intent\"}}}";
        string signature = Sign("whsec_test_secret", payload);
        BillingWebhookEvent mapped = provider.ConstructEvent(payload, signature);
        Assert.Equal(BillingEventKind.Ignored, mapped.Kind);

        string tampered = payload.Replace("pi_1", "pi_9", StringComparison.Ordinal);
        AppException ex = Assert.Throws<AppException>(() => provider.ConstructEvent(tampered, signature));
        Assert.Equal(ErrorCodes.BillingInvalidSignature, ex.Code);

        StripeBillingProvider unconfigured = new StripeBillingProvider("", "", "");
        AppException notConfigured = Assert.Throws<AppException>(() => unconfigured.ConstructEvent(payload, signature));
        Assert.Equal(ErrorCodes.BillingNotConfigured, notConfigured.Code);
    }

    /// <summary>Builds a Stripe-style webhook signature header for a payload.</summary>
    /// <param name="secret">Webhook signing secret.</param>
    /// <param name="payload">Raw payload.</param>
    /// <returns>The Stripe-Signature header value.</returns>
    private static string Sign(string secret, string payload)
    {
        long timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        string signedPayload = timestamp + "." + payload;
        using (HMACSHA256 hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret)))
        {
            byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(signedPayload));
            string hex = Convert.ToHexString(hash).ToLowerInvariant();
            return "t=" + timestamp + ",v1=" + hex;
        }
    }

    private static ClosetItem Item(GarmentCategory category, ColorCode color, bool unconfirmed = false)
    {
        ClosetItem item = new ClosetItem
        {
            Id = Guid.NewGuid(),
            Category = category,
            Color = color,
            Season = SeasonCode.AllSeason,
            HasUnconfirmedTags = unconfirmed,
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

            return EncodePng(bitmap);
        }
    }

    private static SKBitmap NewBitmap(int width, int height, SKColor color)
    {
        SKBitmap bitmap = new SKBitmap(width, height);
        using (SKCanvas canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(color);
        }

        return bitmap;
    }

    private static byte[] EncodePng(SKBitmap bitmap)
    {
        using (SKData data = bitmap.Encode(SKEncodedImageFormat.Png, 100))
        {
            return data.ToArray();
        }
    }
}
