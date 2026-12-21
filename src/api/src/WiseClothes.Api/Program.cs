using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using WiseClothes.Application;
using WiseClothes.Domain;
using WiseClothes.Infrastructure;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Structured JSON logs outside Development (parseable by log shippers;
// dev keeps the readable console format).
if (!builder.Environment.IsDevelopment())
{
    builder.Logging.AddJsonConsole();
}

// ---- Configuration (composition root) ----
string connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Host=localhost;Port=5432;Database=wiseclothes;Username=wiseclothes;Password=wiseclothes_dev";
string? databaseProvider = builder.Configuration["Database:Provider"];
string storageRoot = builder.Configuration["Storage:RootPath"] ?? "data/uploads";
string? storageProvider = builder.Configuration["Storage:Provider"];
string? azureConnectionString = builder.Configuration["Storage:AzureConnectionString"];
string? azureContainerName = builder.Configuration["Storage:AzureContainerName"];
string? stripeSecretKey = builder.Configuration["Stripe:SecretKey"];
string? stripeWebhookSecret = builder.Configuration["Stripe:WebhookSecret"];
string? stripePriceId = builder.Configuration["Stripe:PriceId"];
string stripeSuccessUrl = builder.Configuration["Stripe:SuccessUrl"] ?? "http://localhost:4200/profile?checkout=success";
string stripeCancelUrl = builder.Configuration["Stripe:CancelUrl"] ?? "http://localhost:4200/profile?checkout=cancelled";
if (!Path.IsPathRooted(storageRoot))
{
    storageRoot = Path.Combine(builder.Environment.ContentRootPath, storageRoot);
}

string jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "wiseclothes";
string jwtAudience = builder.Configuration["Jwt:Audience"] ?? "wiseclothes-clients";
string? jwtSigningKey = builder.Configuration["Jwt:SigningKey"];
if (string.IsNullOrWhiteSpace(jwtSigningKey))
{
    if (!builder.Environment.IsDevelopment())
    {
        throw new InvalidOperationException("Jwt:SigningKey must be configured outside Development.");
    }

    jwtSigningKey = "wiseclothes-development-signing-key-change-me-32";
}

bool requireInviteCode = bool.TryParse(builder.Configuration["Auth:RequireInviteCode"], out bool requireInvite) && requireInvite;
bool requireVerifiedEmail = bool.TryParse(builder.Configuration["Auth:RequireVerifiedEmail"], out bool verifiedRequired) && verifiedRequired;
bool devActivationEnabled = builder.Configuration["Billing:DevActivationEnabled"] is string billingValue
    ? bool.TryParse(billingValue, out bool billingParsed) && billingParsed
    : builder.Environment.IsDevelopment();
string appBaseUrl = builder.Configuration["App:BaseUrl"] ?? "http://localhost:4200";
AuthSettings authSettings = new AuthSettings(requireInviteCode, devActivationEnabled, requireVerifiedEmail, appBaseUrl);

AiSettings aiSettings = new AiSettings(
    builder.Configuration["Ai:Provider"] ?? "Heuristic",
    builder.Configuration["Ai:OllamaBaseUrl"] ?? "http://localhost:11434",
    builder.Configuration["Ai:OllamaTextModel"] ?? "qwen2.5:7b-instruct",
    builder.Configuration["Ai:OllamaVisionModel"] ?? "qwen2.5vl:7b");

EmailSettings emailSettings = new EmailSettings(
    builder.Configuration["Email:Provider"] ?? "Log",
    builder.Configuration["Email:FromAddress"] ?? "no-reply@wiseclothes.local",
    builder.Configuration["Email:FromName"] ?? "WiseClothes",
    builder.Configuration["Email:SmtpHost"],
    int.TryParse(builder.Configuration["Email:SmtpPort"], out int smtpPort) ? smtpPort : 587,
    builder.Configuration["Email:SmtpUser"],
    builder.Configuration["Email:SmtpPassword"]);

// ---- Services ----
builder.Services.AddWiseClothesInfrastructure(
    connectionString,
    databaseProvider,
    storageRoot,
    jwtSigningKey,
    jwtIssuer,
    jwtAudience,
    registerScanHostedService: true,
    storageProvider: storageProvider,
    azureConnectionString: azureConnectionString,
    azureContainerName: azureContainerName,
    stripeSecretKey: stripeSecretKey,
    stripeWebhookSecret: stripeWebhookSecret,
    stripePriceId: stripePriceId,
    emailSettings: emailSettings,
    aiSettings: aiSettings);
builder.Services.AddScoped<AuthService>(provider => new AuthService(
    provider.GetRequiredService<IAppDbContext>(),
    provider.GetRequiredService<IPasswordHasher>(),
    provider.GetRequiredService<IJwtTokenService>(),
    provider.GetRequiredService<IClock>(),
    provider.GetRequiredService<MeterService>(),
    authSettings,
    provider.GetRequiredService<IEmailSender>(),
    provider.GetRequiredService<ILogger<AuthService>>()));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSigningKey)),
            ClockSkew = TimeSpan.FromSeconds(30),
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddHealthChecks().AddDbContextCheck<WiseClothesDbContext>("database");
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddCors(options =>
{
    string[] origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
        ?? new[] { "http://localhost:4200" };
    options.AddPolicy("web", policy =>
        policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials());
});
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("auth", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 120,
            Window = TimeSpan.FromMinutes(1),
        }));
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

WebApplication app = builder.Build();

// ---- Persistence bootstrap ----
using (IServiceScope scope = app.Services.CreateScope())
{
    WiseClothesDbContext db = scope.ServiceProvider.GetRequiredService<WiseClothesDbContext>();
    if (db.Database.ProviderName?.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) == true)
    {
        await db.Database.EnsureCreatedAsync();
    }
    else
    {
        await db.Database.MigrateAsync();
    }
}

// ---- Pipeline ----
app.Use(async (HttpContext context, Func<Task> next) =>
{
    try
    {
        await next();
    }
    catch (AppException ex)
    {
        context.Response.StatusCode = ex.StatusCode;
        await context.Response.WriteAsJsonAsync(new { code = ex.Code, message = ex.Message });
    }
});
app.UseRateLimiter();
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors("web");
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

RouteGroupBuilder api = app.MapGroup("/api/v1").RequireAuthorization();

// Health (anonymous): live process + database reachability as JSON.
app.MapHealthChecks("/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    ResponseWriter = async (HttpContext context, Microsoft.Extensions.Diagnostics.HealthChecks.HealthReport report) =>
    {
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(entry => new
            {
                name = entry.Key,
                status = entry.Value.Status.ToString(),
            }),
        });
    },
}).AllowAnonymous();

// ---- Auth ----
RouteGroupBuilder auth = app.MapGroup("/api/v1/auth").RequireRateLimiting("auth");
auth.MapPost("/register", async (RegisterRequest request, AuthService service, CancellationToken ct) =>
{
    AuthResponse response = await service.RegisterAsync(request, ct);
    return Results.Created("/api/v1/me", response);
}).AllowAnonymous().WithName("Register").WithSummary("Register a new account");
auth.MapPost("/login", async (LoginRequest request, AuthService service, CancellationToken ct) =>
    Results.Ok(await service.LoginAsync(request, ct))).AllowAnonymous().WithName("Login").WithSummary("Sign in");
auth.MapPost("/refresh", async (RefreshRequest request, AuthService service, CancellationToken ct) =>
    Results.Ok(await service.RefreshAsync(request, ct))).AllowAnonymous().WithName("Refresh").WithSummary("Rotate refresh token");
auth.MapPost("/email/verify", async (VerifyEmailRequest request, AuthService service, CancellationToken ct) =>
{
    await service.VerifyEmailAsync(request, ct);
    return Results.NoContent();
}).AllowAnonymous().WithName("VerifyEmail").WithSummary("Verify email with the emailed token");
auth.MapPost("/email/resend", async (HttpContext context, AuthService service, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, service, ct);
    await service.ResendVerificationAsync(user, ct);
    return Results.NoContent();
}).RequireAuthorization().WithName("ResendVerification").WithSummary("Re-send the verification email");
auth.MapPost("/password/forgot", async (ForgotPasswordRequest request, AuthService service, CancellationToken ct) =>
{
    await service.ForgotPasswordAsync(request, ct);
    return Results.NoContent();
}).AllowAnonymous().WithName("ForgotPassword").WithSummary("Request a password-reset email (always generic)");
auth.MapPost("/password/reset", async (ResetPasswordRequest request, AuthService service, CancellationToken ct) =>
{
    await service.ResetPasswordAsync(request, ct);
    return Results.NoContent();
}).AllowAnonymous().WithName("ResetPassword").WithSummary("Set a new password with the emailed token");
auth.MapPost("/logout", async (HttpContext context, LogoutRequest request, AuthService service, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, service, ct);
    await service.LogoutAsync(user.Id, request, ct);
    return Results.NoContent();
}).RequireAuthorization().WithName("Logout").WithSummary("Sign out");

// ---- Profile / meters / entitlement / invites ----
api.MapGet("/me", async (HttpContext context, AuthService service, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, service, ct);
    return Results.Ok(await service.GetProfileAsync(user, ct));
}).WithName("GetMe").WithSummary("Current profile with meters");
api.MapPatch("/me", async (HttpContext context, UpdateProfileRequest request, AuthService service, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, service, ct);
    return Results.Ok(await service.UpdateProfileAsync(user, request, ct));
}).WithName("UpdateMe").WithSummary("Update profile preferences");
api.MapGet("/me/meters", async (HttpContext context, AuthService service, MeterService meters, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, service, ct);
    return Results.Ok(await meters.GetSummaryAsync(user, ct));
}).WithName("GetMeters").WithSummary("Usage meter snapshot");
api.MapGet("/me/export", async (HttpContext context, AuthService auth, AccountService accounts, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    Dictionary<string, object?> export = await accounts.ExportAsync(user, ct);
    byte[] json = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(export);
    return Results.File(json, "application/json", $"wiseclothes-export-{user.Id:N}.json");
}).WithName("ExportAccount").WithSummary("Download all data stored about me (JSON)");
api.MapDelete("/me", async (HttpContext context, [Microsoft.AspNetCore.Mvc.FromBody] DeleteAccountRequest request, AuthService auth, AccountService accounts, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    await accounts.DeleteAsync(user, request, ct);
    return Results.NoContent();
}).WithName("DeleteAccount").WithSummary("Delete my account (password re-authentication)");
api.MapPost("/me/entitlement/activate", async (HttpContext context, AuthService service, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, service, ct);
    return Results.Ok(await service.ActivatePremiumDevAsync(user, ct));
}).WithName("ActivatePremiumDev").WithSummary("Development-only Premium activation (30 days)");
api.MapPost("/me/entitlement/checkout", async (HttpContext context, CheckoutRequest? request, AuthService auth, BillingService billing, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    CheckoutSessionResult session = await billing.CreateCheckoutSessionAsync(
        user,
        string.IsNullOrWhiteSpace(request?.SuccessUrl) ? stripeSuccessUrl : request.SuccessUrl,
        string.IsNullOrWhiteSpace(request?.CancelUrl) ? stripeCancelUrl : request.CancelUrl,
        ct);
    return Results.Ok(session);
}).WithName("CreatePremiumCheckout").WithSummary("Create a Stripe Checkout session for Premium");
api.MapPost("/me/invite-codes", async (HttpContext context, CreateInviteRequest request, AuthService service, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, service, ct);
    InviteCodeResponse created = await service.CreateInviteCodeAsync(user.Id, request.MaxUses ?? 1, ct);
    return Results.Created("/api/v1/me/invite-codes", created);
}).WithName("CreateInviteCode").WithSummary("Create an invite code for the beta");

// ---- Weather ----
api.MapGet("/weather/cities", (WeatherService weather) =>
    Results.Ok(weather.ListCities())).WithName("ListCities").WithSummary("Selectable weather cities");
api.MapGet("/weather/forecast", async (string cityId, DateOnly date, WeatherService weather, CancellationToken ct) =>
    Results.Ok(await weather.GetForecastAsync(cityId, date, ct))).WithName("GetForecast").WithSummary("Forecast for a city and date");

// ---- Closet ----
api.MapGet("/items", async (HttpContext context, GarmentCategory? category, OccasionCode? occasion, bool? unconfirmedOnly, int? page, int? pageSize, AuthService auth, ClosetService closet, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    ClosetListQuery query = new ClosetListQuery(category, occasion, unconfirmedOnly ?? false, page ?? 1, pageSize ?? 50);
    return Results.Ok(await closet.ListAsync(user, query, ct));
}).WithName("ListItems").WithSummary("List closet items");
api.MapPost("/items", async (HttpContext context, ItemTagsRequest request, AuthService auth, ClosetService closet, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    ClosetItemDto created = await closet.CreateManualAsync(user, request, ct);
    return Results.Created($"/api/v1/items/{created.Id}", created);
}).WithName("CreateItem").WithSummary("Create a manually entered closet item");
api.MapGet("/items/{itemId:guid}", async (HttpContext context, Guid itemId, AuthService auth, ClosetService closet, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    ClosetItem item = await closet.GetOwnedAsync(user, itemId, ct);
    return Results.Ok(ItemForApi(item));
}).WithName("GetItem").WithSummary("Get one closet item");
api.MapPut("/items/{itemId:guid}/tags", async (HttpContext context, Guid itemId, ItemTagsRequest request, AuthService auth, ClosetService closet, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    return Results.Ok(await closet.UpdateTagsAsync(user, itemId, request, ct));
}).WithName("ConfirmItemTags").WithSummary("Confirm or correct item tags");
api.MapDelete("/items/{itemId:guid}", async (HttpContext context, Guid itemId, AuthService auth, ClosetService closet, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    await closet.DeleteAsync(user, itemId, ct);
    return Results.NoContent();
}).WithName("DeleteItem").WithSummary("Remove a closet item");
api.MapGet("/items/{itemId:guid}/images/{role}", async (HttpContext context, Guid itemId, string role, AuthService auth, ClosetService closet, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    ItemImageContent content = await closet.OpenImageAsync(user, itemId, role, ct);
    return Results.Stream(content.Content, content.ContentType);
}).WithName("GetItemImage").WithSummary("Stream an item image (owner or published community item)");

// ---- Scans ----
api.MapPost("/scans", async (HttpContext context, IFormFile file, string? contentType, AuthService auth, ScanService scans, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    using (MemoryStream memory = new MemoryStream())
    {
        await file.CopyToAsync(memory, ct);
        memory.Position = 0;
        ScanCreatedResponse created = await scans.CreateScanAsync(user, memory, contentType ?? file.ContentType, ct);
        return Results.Accepted($"/api/v1/scans/{created.ScanJobId}", created);
    }
}).WithName("CreateScan").WithSummary("Upload a garment photo for async AI tagging").DisableAntiforgery();
api.MapGet("/scans/{scanJobId:guid}", async (HttpContext context, Guid scanJobId, AuthService auth, ScanService scans, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    return Results.Ok(await scans.GetScanAsync(user, scanJobId, ct));
}).WithName("GetScan").WithSummary("Poll scan status");

// ---- Outfits ----
api.MapGet("/outfits", async (HttpContext context, int? page, int? pageSize, AuthService auth, OutfitService outfits, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    return Results.Ok(await outfits.ListAsync(user, page ?? 1, pageSize ?? 50, ct));
}).WithName("ListOutfits").WithSummary("List outfits");
api.MapPost("/outfits", async (HttpContext context, CreateOutfitRequest request, AuthService auth, OutfitService outfits, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    OutfitDto created = await outfits.CreateManualAsync(user, request, ct);
    return Results.Created($"/api/v1/outfits/{created.Id}", created);
}).WithName("CreateOutfit").WithSummary("Create an outfit with the manual builder (free)");
api.MapPost("/outfits/generate", async (HttpContext context, GenerateOutfitsRequest request, AuthService auth, OutfitService outfits, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    return Results.Ok(await outfits.GenerateAsync(user, request, ct));
}).WithName("GenerateOutfits").WithSummary("Generate outfits (metered per outfit shown)");
api.MapGet("/outfits/{outfitId:guid}", async (HttpContext context, Guid outfitId, AuthService auth, OutfitService outfits, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    Outfit outfit = await outfits.GetOwnedAsync(user, outfitId, ct);
    return Results.Ok(OutfitForApi(outfit));
}).WithName("GetOutfit").WithSummary("Get one outfit");
api.MapPatch("/outfits/{outfitId:guid}", async (HttpContext context, Guid outfitId, UpdateOutfitRequest request, AuthService auth, OutfitService outfits, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    return Results.Ok(await outfits.UpdateAsync(user, outfitId, request.Title, request.Occasion, request.Season, ct));
}).WithName("UpdateOutfit").WithSummary("Update outfit title/occasion/season (free)");
api.MapDelete("/outfits/{outfitId:guid}", async (HttpContext context, Guid outfitId, AuthService auth, OutfitService outfits, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    await outfits.DeleteAsync(user, outfitId, ct);
    return Results.NoContent();
}).WithName("DeleteOutfit").WithSummary("Delete an outfit");
api.MapPost("/outfits/{outfitId:guid}/items", async (HttpContext context, Guid outfitId, AddOutfitItemRequest request, AuthService auth, OutfitService outfits, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    return Results.Ok(await outfits.AddItemAsync(user, outfitId, request, ct));
}).WithName("AddOutfitItem").WithSummary("Add an item to an outfit (free)");
api.MapPost("/outfits/{outfitId:guid}/swap", async (HttpContext context, Guid outfitId, SwapOutfitItemRequest request, AuthService auth, OutfitService outfits, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    return Results.Ok(await outfits.SwapItemAsync(user, outfitId, request, ct));
}).WithName("SwapOutfitItem").WithSummary("Swap an outfit item for another of the same slot (free)");
api.MapDelete("/outfits/{outfitId:guid}/items/{outfitItemId:guid}", async (HttpContext context, Guid outfitId, Guid outfitItemId, AuthService auth, OutfitService outfits, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    return Results.Ok(await outfits.RemoveItemAsync(user, outfitId, outfitItemId, ct));
}).WithName("RemoveOutfitItem").WithSummary("Remove an item from an outfit (free)");

// ---- Calendar ----
api.MapGet("/calendar", async (HttpContext context, DateOnly? from, DateOnly? to, AuthService auth, CalendarService calendar, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);
    DateOnly start = from ?? new DateOnly(today.Year, today.Month, 1);
    DateOnly end = to ?? start.AddMonths(1).AddDays(-1);
    return Results.Ok(await calendar.ListRangeAsync(user, start, end, ct));
}).WithName("ListCalendar").WithSummary("List calendar entries in a range");
api.MapPost("/calendar", async (HttpContext context, CreateCalendarEntryRequest request, AuthService auth, CalendarService calendar, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    CalendarEntryDto created = await calendar.CreateAsync(user, request, ct);
    return Results.Created($"/api/v1/calendar/{created.Id}", created);
}).WithName("CreateCalendarEntry").WithSummary("Plan or log an outfit for a day (weather snapshotted)");
api.MapPatch("/calendar/{entryId:guid}", async (HttpContext context, Guid entryId, UpdateCalendarEntryRequest request, AuthService auth, CalendarService calendar, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    return Results.Ok(await calendar.UpdateAsync(user, entryId, request, ct));
}).WithName("UpdateCalendarEntry").WithSummary("Update a calendar entry");
api.MapDelete("/calendar/{entryId:guid}", async (HttpContext context, Guid entryId, AuthService auth, CalendarService calendar, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    await calendar.DeleteAsync(user, entryId, ct);
    return Results.NoContent();
}).WithName("DeleteCalendarEntry").WithSummary("Delete a calendar entry");

// ---- Community ----
api.MapGet("/community/feed", async (int? page, int? pageSize, CommunityService community, CancellationToken ct) =>
    Results.Ok(await community.FeedAsync(page ?? 1, pageSize ?? 20, ct))).WithName("CommunityFeed").WithSummary("Published community outfits");
api.MapGet("/community/saved", async (HttpContext context, AuthService auth, CommunityService community, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    return Results.Ok(await community.SavedAsync(user, ct));
}).WithName("CommunitySaved").WithSummary("Saved community posts");
api.MapPost("/community/posts", async (HttpContext context, PublishPostRequest request, AuthService auth, CommunityService community, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    CommunityPostDto created = await community.PublishAsync(user, request, ct);
    return Results.Created($"/api/v1/community/posts/{created.Id}", created);
}).WithName("PublishCommunityPost").WithSummary("Publish an outfit to the community");
api.MapDelete("/community/posts/{postId:guid}", async (HttpContext context, Guid postId, AuthService auth, CommunityService community, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    await community.UnpublishAsync(user, postId, ct);
    return Results.NoContent();
}).WithName("UnpublishCommunityPost").WithSummary("Unpublish a community post");
api.MapPost("/community/posts/{postId:guid}/like", async (HttpContext context, Guid postId, AuthService auth, CommunityService community, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    return Results.Ok(await community.ToggleLikeAsync(user, postId, ct));
}).WithName("ToggleCommunityLike").WithSummary("Toggle a like");
api.MapPost("/community/posts/{postId:guid}/save", async (HttpContext context, Guid postId, AuthService auth, CommunityService community, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    return Results.Ok(await community.ToggleSaveAsync(user, postId, ct));
}).WithName("ToggleCommunitySave").WithSummary("Toggle a save");
api.MapPost("/community/posts/{postId:guid}/recreate", async (HttpContext context, Guid postId, AuthService auth, CommunityService community, CancellationToken ct) =>
{
    User user = await CurrentUserAsync(context, auth, ct);
    RecreateResponse recreated = await community.RecreateAsync(user, postId, ct);
    return Results.Created($"/api/v1/outfits/{recreated.Outfit.Id}", recreated);
}).WithName("RecreateCommunityPost").WithSummary("Recreate from your own closet (free)");

// ---- Billing webhook (Stripe; signature-verified, anonymous by design) ----
app.MapPost("/billing/webhook", async (HttpContext context, BillingService billing, CancellationToken ct) =>
{
    using StreamReader reader = new StreamReader(context.Request.Body);
    string payload = await reader.ReadToEndAsync(ct);
    string signature = context.Request.Headers["Stripe-Signature"].ToString();
    BillingEventKind kind = await billing.HandleWebhookAsync(payload, signature, ct);
    return Results.Ok(new { received = true, kind = kind.ToString() });
}).AllowAnonymous().WithName("StripeWebhook").WithSummary("Stripe billing webhook (signature verified)");

// ---- Development seed (Development environment only) ----
if (app.Environment.IsDevelopment())
{
    app.MapPost("/dev/seed", async (IAppDbContext db, IPasswordHasher passwords, IClock clock, CancellationToken ct) =>
    {
        string email = AuthService.NormalizeEmail("demo@wiseclothes.dev");
        User? existing = await db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
        if (existing is not null)
        {
            return Results.Ok(new { email, password = "Demo123!", userId = existing.Id, created = false });
        }

        User demo = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            DisplayName = "Demo Closet",
            PasswordHash = passwords.Hash("Demo123!"),
            Locale = "en-US",
            TimeZoneId = "America/New_York",
            PreferredCityId = "new_york",
            TemperatureUnit = TemperatureUnit.Fahrenheit,
            DefaultSizeSystem = SizeSystem.US,
            SubscriptionTier = SubscriptionTier.Free,
            CreatedAtUtc = clock.UtcNow,
        };
        db.Users.Add(demo);

        (GarmentCategory Category, ColorCode Color, OccasionCode Occasion, SeasonCode Season, string Label)[] samples = new[]
        {
            (GarmentCategory.Top, ColorCode.White, OccasionCode.Casual, SeasonCode.AllSeason, "White tee"),
            (GarmentCategory.Top, ColorCode.Blue, OccasionCode.Work, SeasonCode.AllSeason, "Blue shirt"),
            (GarmentCategory.Bottom, ColorCode.Navy, OccasionCode.Casual, SeasonCode.AllSeason, "Jeans"),
            (GarmentCategory.Bottom, ColorCode.Black, OccasionCode.Formal, SeasonCode.AllSeason, "Black trousers"),
            (GarmentCategory.Layer, ColorCode.Gray, OccasionCode.Casual, SeasonCode.Autumn, "Gray hoodie"),
            (GarmentCategory.Footwear, ColorCode.White, OccasionCode.Casual, SeasonCode.AllSeason, "White sneakers"),
            (GarmentCategory.Footwear, ColorCode.Black, OccasionCode.Formal, SeasonCode.AllSeason, "Black shoes"),
            (GarmentCategory.Dress, ColorCode.Red, OccasionCode.Evening, SeasonCode.Summer, "Red dress"),
        };
        List<ClosetItem> createdItems = new List<ClosetItem>();
        foreach ((GarmentCategory category, ColorCode color, OccasionCode occasion, SeasonCode season, string label) in samples)
        {
            ClosetItem item = new ClosetItem
            {
                Id = Guid.NewGuid(),
                UserId = demo.Id,
                Category = category,
                Color = color,
                Pattern = PatternCode.Solid,
                Season = season,
                Fit = FitCode.Regular,
                SizeLabel = "M",
                SizeSystem = SizeSystem.US,
                Brand = label,
                HasUnconfirmedTags = false,
                CreatedAtUtc = clock.UtcNow,
            };
            item.SetOccasions(new[] { occasion });
            db.ClosetItems.Add(item);
            createdItems.Add(item);
        }

        Outfit outfit = new Outfit
        {
            Id = Guid.NewGuid(),
            UserId = demo.Id,
            Title = "Demo casual outfit",
            Source = OutfitSource.Manual,
            Occasion = OccasionCode.Casual,
            Season = SeasonCode.AllSeason,
            CreatedAtUtc = clock.UtcNow,
        };
        ClosetItem top = createdItems[0];
        ClosetItem bottom = createdItems[2];
        ClosetItem shoes = createdItems[5];
        outfit.Items.Add(new OutfitItem { Id = Guid.NewGuid(), ClosetItemId = top.Id, Slot = GarmentCategory.Top, SortOrder = 0 });
        outfit.Items.Add(new OutfitItem { Id = Guid.NewGuid(), ClosetItemId = bottom.Id, Slot = GarmentCategory.Bottom, SortOrder = 1 });
        outfit.Items.Add(new OutfitItem { Id = Guid.NewGuid(), ClosetItemId = shoes.Id, Slot = GarmentCategory.Footwear, SortOrder = 2 });
        db.Outfits.Add(outfit);
        db.CommunityPosts.Add(new CommunityPost
        {
            Id = Guid.NewGuid(),
            UserId = demo.Id,
            OutfitId = outfit.Id,
            Caption = "Seed community outfit",
            IsPublished = true,
            CreatedAtUtc = clock.UtcNow,
        });
        await db.SaveChangesAsync(ct);
        return Results.Created("/dev/seed", new { email, password = "Demo123!", userId = demo.Id, created = true });
    }).WithName("DevSeed").WithSummary("Create the demo account and closet (Development only)");
}

app.Run();

static async Task<User> CurrentUserAsync(HttpContext context, AuthService auth, CancellationToken cancellationToken)
{
    string? idValue = context.User.FindFirstValue("sub") ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);
    if (idValue is null || !Guid.TryParse(idValue, out Guid userId))
    {
        throw AppException.Unauthorized(ErrorCodes.InvalidCredentials, "Authentication required.");
    }

    return await auth.GetUserAsync(userId, cancellationToken);
}

static ClosetItemDto ItemForApi(ClosetItem item) => Mapping.ToDto(item);

static OutfitDto OutfitForApi(Outfit outfit) => Mapping.ToDto(outfit);
