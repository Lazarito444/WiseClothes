using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SkiaSharp;

namespace WiseClothes.IntegrationTests;

/// <summary>
/// End-to-end API tests against SQLite + the real HTTP pipeline (JWT,
/// hosted scan processor, meters). Each test registers its own user.
/// </summary>
public sealed class ApiIntegrationTests : IClassFixture<WiseClothesApiFactory>
{
    private readonly WiseClothesApiFactory _factory;

    /// <summary>Creates the tests with a shared factory.</summary>
    /// <param name="factory">Test server factory.</param>
    public ApiIntegrationTests(WiseClothesApiFactory factory)
    {
        _factory = factory;
    }

    /// <summary>Health is anonymous; profile requires a token.</summary>
    [Fact]
    public async Task HealthAndAuthGuards()
    {
        using HttpClient client = _factory.CreateClient();
        HttpResponseMessage health = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);

        HttpResponseMessage me = await client.GetAsync("/api/v1/me");
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    /// <summary>Register, login, refresh rotation, and duplicate-email guards.</summary>
    [Fact]
    public async Task AuthFlowRotatesRefreshTokens()
    {
        string email = NewEmail("auth");
        using HttpClient client = _factory.CreateClient();
        AuthTokens tokens = await RegisterAsync(client, email);

        HttpResponseMessage duplicate = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email,
            password = "Password123!",
            displayName = "Duplicate",
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        HttpResponseMessage badLogin = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password = "wrong-password" });
        Assert.Equal(HttpStatusCode.Unauthorized, badLogin.StatusCode);

        HttpResponseMessage refresh = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = tokens.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
        using JsonDocument refreshed = await JsonDocument.ParseAsync(await refresh.Content.ReadAsStreamAsync());
        string newRefresh = refreshed.RootElement.GetProperty("refreshToken").GetString()!;
        Assert.NotEqual(tokens.RefreshToken, newRefresh);

        HttpResponseMessage reuse = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = tokens.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
    }

    /// <summary>Manual items, metered generation, calendar snapshot, community publish/recreate.</summary>
    [Fact]
    public async Task ClosetOutfitsCalendarAndCommunityFlow()
    {
        using HttpClient client = AuthedClient(await RegisterAsync(_factory.CreateClient(), NewEmail("flow")));

        string topId = await CreateItemAsync(client, "Top", "White", "Casual");
        string bottomId = await CreateItemAsync(client, "Bottom", "Navy", "Casual");
        string shoesId = await CreateItemAsync(client, "Footwear", "Black", "Casual");
        Assert.False(string.IsNullOrWhiteSpace(topId) && string.IsNullOrWhiteSpace(bottomId) && string.IsNullOrWhiteSpace(shoesId));

        // Variants so at least two distinct combinations exist to generate.
        await CreateItemAsync(client, "Top", "Blue", "Casual");
        await CreateItemAsync(client, "Bottom", "Black", "Casual");
        await CreateItemAsync(client, "Footwear", "White", "Casual");

        // Regression: listing without optional query params must not 400.
        HttpResponseMessage listItems = await client.GetAsync("/api/v1/items");
        Assert.Equal(HttpStatusCode.OK, listItems.StatusCode);
        using JsonDocument listDoc = await JsonDocument.ParseAsync(await listItems.Content.ReadAsStreamAsync());
        Assert.True(listDoc.RootElement.GetProperty("totalCount").GetInt32() >= 6);

        HttpResponseMessage generate = await client.PostAsJsonAsync("/api/v1/outfits/generate", new
        {
            occasion = "Casual",
            date = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)).ToString("yyyy-MM-dd"),
            cityId = "new_york",
            count = 2,
        });
        Assert.Equal(HttpStatusCode.OK, generate.StatusCode);
        using JsonDocument generated = await JsonDocument.ParseAsync(await generate.Content.ReadAsStreamAsync());
        JsonElement outfits = generated.RootElement.GetProperty("outfits");
        Assert.Equal(2, outfits.GetArrayLength());
        Assert.Equal(2, generated.RootElement.GetProperty("meters").GetProperty("generationsUsedThisWeek").GetInt32());
        string outfitId = outfits[0].GetProperty("id").GetString()!;

        string entryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)).ToString("yyyy-MM-dd");
        HttpResponseMessage calendar = await client.PostAsJsonAsync("/api/v1/calendar", new
        {
            outfitId,
            date = entryDate,
            kind = "Planned",
            cityId = "new_york",
        });
        Assert.Equal(HttpStatusCode.Created, calendar.StatusCode);
        using JsonDocument entry = await JsonDocument.ParseAsync(await calendar.Content.ReadAsStreamAsync());
        Assert.Equal("new_york", entry.RootElement.GetProperty("weatherCityId").GetString());
        Assert.True(entry.RootElement.GetProperty("weatherTempMaxC").ValueKind == JsonValueKind.Number);

        HttpResponseMessage publish = await client.PostAsJsonAsync("/api/v1/community/posts", new { outfitId, caption = "test outfit" });
        Assert.Equal(HttpStatusCode.Created, publish.StatusCode);
        using JsonDocument post = await JsonDocument.ParseAsync(await publish.Content.ReadAsStreamAsync());
        string postId = post.RootElement.GetProperty("id").GetString()!;

        HttpResponseMessage feed = await client.GetAsync("/api/v1/community/feed?page=1&pageSize=20");
        Assert.Equal(HttpStatusCode.OK, feed.StatusCode);

        // Second user recreates the outfit from their own closet.
        using HttpClient other = AuthedClient(await RegisterAsync(_factory.CreateClient(), NewEmail("other")));
        await CreateItemAsync(other, "Top", "Blue", "Casual");
        await CreateItemAsync(other, "Bottom", "Black", "Casual");
        await CreateItemAsync(other, "Footwear", "White", "Casual");
        HttpResponseMessage recreate = await other.PostAsync($"/api/v1/community/posts/{postId}/recreate", null);
        Assert.Equal(HttpStatusCode.Created, recreate.StatusCode);
        using JsonDocument recreated = await JsonDocument.ParseAsync(await recreate.Content.ReadAsStreamAsync());
        Assert.Equal("CommunityRecreated", recreated.RootElement.GetProperty("outfit").GetProperty("source").GetString());
        Assert.Equal(0, recreated.RootElement.GetProperty("unmatchedSlots").GetArrayLength());
    }

    /// <summary>Uploaded scan is tagged asynchronously, metered once, and confirmable.</summary>
    [Fact]
    public async Task ScanUploadTagsAndCountsOnce()
    {
        using HttpClient client = AuthedClient(await RegisterAsync(_factory.CreateClient(), NewEmail("scan")));

        byte[] png = GarmentPng();
        using MultipartFormDataContent form = new MultipartFormDataContent();
        ByteArrayContent fileContent = new ByteArrayContent(png);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(fileContent, "file", "garment.png");

        HttpResponseMessage upload = await client.PostAsync("/api/v1/scans", form);
        Assert.Equal(HttpStatusCode.Accepted, upload.StatusCode);
        using JsonDocument accepted = await JsonDocument.ParseAsync(await upload.Content.ReadAsStreamAsync());
        string scanJobId = accepted.RootElement.GetProperty("scanJobId").GetString()!;
        string itemId = accepted.RootElement.GetProperty("closetItemId").GetString()!;

        string status = string.Empty;
        for (int attempt = 0; attempt < 30; attempt++)
        {
            HttpResponseMessage poll = await client.GetAsync($"/api/v1/scans/{scanJobId}");
            Assert.Equal(HttpStatusCode.OK, poll.StatusCode);
            using JsonDocument doc = await JsonDocument.ParseAsync(await poll.Content.ReadAsStreamAsync());
            status = doc.RootElement.GetProperty("status").GetString()!;
            if (status == "Tagged" || status == "NeedsRetake" || status == "Failed")
            {
                if (status == "Tagged")
                {
                    Assert.True(doc.RootElement.GetProperty("item").GetProperty("hasUnconfirmedTags").GetBoolean());
                }

                break;
            }

            await Task.Delay(500);
        }

        Assert.Equal("Tagged", status);

        HttpResponseMessage confirm = await client.PutAsJsonAsync($"/api/v1/items/{itemId}/tags", new
        {
            category = "Top",
            color = "Blue",
            pattern = "Solid",
            season = "AllSeason",
            occasions = new[] { "Casual" },
            fit = "Regular",
            sizeLabel = "M",
            sizeSystem = "US",
        });
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
        using JsonDocument confirmed = await JsonDocument.ParseAsync(await confirm.Content.ReadAsStreamAsync());
        Assert.False(confirmed.RootElement.GetProperty("hasUnconfirmedTags").GetBoolean());

        HttpResponseMessage meters = await client.GetAsync("/api/v1/me/meters");
        using JsonDocument meterDoc = await JsonDocument.ParseAsync(await meters.Content.ReadAsStreamAsync());
        Assert.Equal(1, meterDoc.RootElement.GetProperty("scansUsedThisMonth").GetInt32());
    }

    /// <summary>Verification links are single use; password reset rotates the password and revokes sessions.</summary>
    [Fact]
    public async Task EmailVerificationAndPasswordReset()
    {
        string email = NewEmail("email");
        using HttpClient client = _factory.CreateClient();
        AuthTokens tokens = await RegisterAsync(client, email);

        string? verifyToken = await _factory.EmailSender.LastTokenForAsync(email);
        Assert.NotNull(verifyToken);
        HttpResponseMessage verified = await client.PostAsJsonAsync("/api/v1/auth/email/verify", new { token = verifyToken });
        Assert.Equal(HttpStatusCode.NoContent, verified.StatusCode);
        HttpResponseMessage replay = await client.PostAsJsonAsync("/api/v1/auth/email/verify", new { token = verifyToken });
        Assert.Equal(HttpStatusCode.BadRequest, replay.StatusCode);

        HttpResponseMessage forgot = await client.PostAsJsonAsync("/api/v1/auth/password/forgot", new { email });
        Assert.Equal(HttpStatusCode.NoContent, forgot.StatusCode);
        string? resetToken = await _factory.EmailSender.LastTokenForAsync(email);
        Assert.NotNull(resetToken);

        HttpResponseMessage reset = await client.PostAsJsonAsync("/api/v1/auth/password/reset", new { token = resetToken, newPassword = "NewPassword456!" });
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);

        HttpResponseMessage oldLogin = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password = "Password123!" });
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);
        HttpResponseMessage newLogin = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password = "NewPassword456!" });
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);

        // Sessions issued before the reset are revoked.
        HttpResponseMessage staleRefresh = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = tokens.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, staleRefresh.StatusCode);

        // Unknown emails get the same generic answer and no email.
        int before = _factory.EmailSender.Messages.Count;
        HttpResponseMessage unknown = await client.PostAsJsonAsync("/api/v1/auth/password/forgot", new { email = NewEmail("nobody") });
        Assert.Equal(HttpStatusCode.NoContent, unknown.StatusCode);
        Assert.Equal(before, _factory.EmailSender.Messages.Count);
    }

    /// <summary>Data export returns the caller's data; deletion revokes the account.</summary>
    [Fact]
    public async Task ExportAndDeleteAccount()
    {
        string email = NewEmail("privacy");
        AuthTokens tokens = await RegisterAsync(_factory.CreateClient(), email);
        using HttpClient client = AuthedClient(tokens);
        await CreateItemAsync(client, "Top", "White", "Casual");

        HttpResponseMessage export = await client.GetAsync("/api/v1/me/export");
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        using JsonDocument exportDoc = await JsonDocument.ParseAsync(await export.Content.ReadAsStreamAsync());
        Assert.Equal(email, exportDoc.RootElement.GetProperty("profile").GetProperty("email").GetString());
        Assert.Equal(1, exportDoc.RootElement.GetProperty("closetItems").GetArrayLength());
        Assert.False(exportDoc.RootElement.GetProperty("profile").TryGetProperty("passwordHash", out _));

        HttpResponseMessage wrongPassword = await client.SendAsync(new HttpRequestMessage(HttpMethod.Delete, "/api/v1/me")
        {
            Content = JsonContent.Create(new { password = "not-the-password" }),
        });
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);

        HttpResponseMessage delete = await client.SendAsync(new HttpRequestMessage(HttpMethod.Delete, "/api/v1/me")
        {
            Content = JsonContent.Create(new { password = "Password123!" }),
        });
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        HttpResponseMessage afterDelete = await client.GetAsync("/api/v1/me");
        Assert.Equal(HttpStatusCode.Unauthorized, afterDelete.StatusCode);

        HttpResponseMessage reuseRefresh = await _factory.CreateClient().PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new { refreshToken = tokens.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, reuseRefresh.StatusCode);
    }

    /// <summary>Development Premium activation lifts the weekly generation cap.</summary>
    [Fact]
    public async Task PremiumActivationIsUnlimited()
    {
        using HttpClient client = AuthedClient(await RegisterAsync(_factory.CreateClient(), NewEmail("premium")));
        HttpResponseMessage activate = await client.PostAsync("/api/v1/me/entitlement/activate", null);
        Assert.Equal(HttpStatusCode.OK, activate.StatusCode);
        using JsonDocument doc = await JsonDocument.ParseAsync(await activate.Content.ReadAsStreamAsync());
        Assert.Equal("Premium", doc.RootElement.GetProperty("subscriptionTier").GetString());
        Assert.Equal(-1, doc.RootElement.GetProperty("meters").GetProperty("generationsLimitThisWeek").GetInt32());
    }

    /// <summary>Stripe webhook grants Premium; bad signatures and unconfigured checkout are rejected.</summary>
    [Fact]
    public async Task StripeWebhookGrantsPremium()
    {
        string email = NewEmail("stripe");
        using HttpClient anon = _factory.CreateClient();
        HttpResponseMessage register = await anon.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email,
            password = "Password123!",
            displayName = "Stripe User",
            locale = "en-US",
            timeZoneId = "UTC",
        });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        using JsonDocument registered = await JsonDocument.ParseAsync(await register.Content.ReadAsStreamAsync());
        string userId = registered.RootElement.GetProperty("user").GetProperty("id").GetString()!;
        string accessToken = registered.RootElement.GetProperty("accessToken").GetString()!;

        string payload = "{\"id\":\"evt_test\",\"object\":\"event\",\"type\":\"checkout.session.completed\",\"data\":{\"object\":{\"id\":\"cs_test\",\"object\":\"checkout.session\",\"mode\":\"subscription\",\"client_reference_id\":\"" + userId + "\",\"customer\":\"cus_test\",\"subscription\":\"sub_test\",\"metadata\":{\"userId\":\"" + userId + "\"}}}}";
        string signature = SignWebhook(WiseClothesApiFactory.WebhookSecret, payload);

        using HttpRequestMessage webhookRequest = new HttpRequestMessage(HttpMethod.Post, "/billing/webhook");
        webhookRequest.Content = new StringContent(payload, Encoding.UTF8, "application/json");
        webhookRequest.Headers.TryAddWithoutValidation("Stripe-Signature", signature);
        HttpResponseMessage webhook = await anon.SendAsync(webhookRequest);
        Assert.Equal(HttpStatusCode.OK, webhook.StatusCode);
        using JsonDocument webhookDoc = await JsonDocument.ParseAsync(await webhook.Content.ReadAsStreamAsync());
        Assert.Equal("CheckoutCompleted", webhookDoc.RootElement.GetProperty("kind").GetString());

        using HttpClient client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        HttpResponseMessage me = await client.GetAsync("/api/v1/me");
        using JsonDocument meDoc = await JsonDocument.ParseAsync(await me.Content.ReadAsStreamAsync());
        Assert.Equal("Premium", meDoc.RootElement.GetProperty("subscriptionTier").GetString());

        // Tampered payload with the original signature is rejected.
        string tampered = payload.Replace("cus_test", "cus_evil", StringComparison.Ordinal);
        using HttpRequestMessage badRequest = new HttpRequestMessage(HttpMethod.Post, "/billing/webhook");
        badRequest.Content = new StringContent(tampered, Encoding.UTF8, "application/json");
        badRequest.Headers.TryAddWithoutValidation("Stripe-Signature", signature);
        HttpResponseMessage badResponse = await anon.SendAsync(badRequest);
        Assert.Equal(HttpStatusCode.BadRequest, badResponse.StatusCode);

        // Checkout without Stripe keys/price configured returns 501 billing_not_configured.
        HttpResponseMessage checkout = await client.PostAsJsonAsync("/api/v1/me/entitlement/checkout", new { });
        Assert.Equal(HttpStatusCode.NotImplemented, checkout.StatusCode);
        using JsonDocument checkoutDoc = await JsonDocument.ParseAsync(await checkout.Content.ReadAsStreamAsync());
        Assert.Equal("billing_not_configured", checkoutDoc.RootElement.GetProperty("code").GetString());
    }

    /// <summary>Builds a Stripe-style webhook signature header for a payload.</summary>
    /// <param name="secret">Webhook signing secret.</param>
    /// <param name="payload">Raw payload.</param>
    /// <returns>The Stripe-Signature header value.</returns>
    private static string SignWebhook(string secret, string payload)
    {
        long timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        string signedPayload = timestamp + "." + payload;
        using (HMACSHA256 hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret)))
        {
            byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(signedPayload));
            return "t=" + timestamp + ",v1=" + Convert.ToHexString(hash).ToLowerInvariant();
        }
    }

    private static string NewEmail(string prefix) => prefix + "-" + Guid.NewGuid().ToString("N")[..8] + "@wiseclothes.test";

    private async Task<AuthTokens> RegisterAsync(HttpClient client, string email)
    {
        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email,
            password = "Password123!",
            displayName = "Test User",
            locale = "en-US",
            timeZoneId = "America/New_York",
            preferredCityId = "new_york",
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using JsonDocument doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return new AuthTokens(
            doc.RootElement.GetProperty("accessToken").GetString()!,
            doc.RootElement.GetProperty("refreshToken").GetString()!);
    }

    private HttpClient AuthedClient(AuthTokens tokens)
    {
        HttpClient client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        return client;
    }

    private static async Task<string> CreateItemAsync(HttpClient client, string category, string color, string occasion)
    {
        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/items", new
        {
            category,
            color,
            pattern = "Solid",
            season = "AllSeason",
            occasions = new[] { occasion },
            fit = "Regular",
            sizeLabel = "M",
            sizeSystem = "US",
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using JsonDocument doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return doc.RootElement.GetProperty("id").GetString()!;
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
