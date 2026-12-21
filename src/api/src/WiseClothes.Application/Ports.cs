using Microsoft.EntityFrameworkCore;
using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>
/// Persistence port implemented by the EF Core DbContext in Infrastructure.
/// Application services depend on this abstraction, never on EF types beyond
/// <see cref="DbSet{T}"/>.
/// </summary>
public interface IAppDbContext
{
    /// <summary>Gets the users set.</summary>
    DbSet<User> Users { get; }

    /// <summary>Gets the refresh tokens set.</summary>
    DbSet<RefreshToken> RefreshTokens { get; }

    /// <summary>Gets the invite codes set.</summary>
    DbSet<InviteCode> InviteCodes { get; }

    /// <summary>Gets the closet items set.</summary>
    DbSet<ClosetItem> ClosetItems { get; }

    /// <summary>Gets the item images set.</summary>
    DbSet<ItemImage> ItemImages { get; }

    /// <summary>Gets the scan jobs set (also the v1 job queue).</summary>
    DbSet<ScanJob> ScanJobs { get; }

    /// <summary>Gets the outfits set.</summary>
    DbSet<Outfit> Outfits { get; }

    /// <summary>Gets the outfit items set.</summary>
    DbSet<OutfitItem> OutfitItems { get; }

    /// <summary>Gets the calendar entries set.</summary>
    DbSet<CalendarEntry> CalendarEntries { get; }

    /// <summary>Gets the community posts set.</summary>
    DbSet<CommunityPost> CommunityPosts { get; }

    /// <summary>Gets the community saves set.</summary>
    DbSet<CommunitySave> CommunitySaves { get; }

    /// <summary>Gets the community likes set.</summary>
    DbSet<CommunityLike> CommunityLikes { get; }

    /// <summary>Gets the scan usage meter events set.</summary>
    DbSet<ScanUsageEvent> ScanUsageEvents { get; }

    /// <summary>Gets the generation usage meter events set.</summary>
    DbSet<GenerationUsageEvent> GenerationUsageEvents { get; }

    /// <summary>Persists all pending changes.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The number of state entries written.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>Clock port so meter windows are testable.</summary>
public interface IClock
{
    /// <summary>Gets the current UTC instant.</summary>
    DateTimeOffset UtcNow { get; }
}

/// <summary>Password hashing port (BCrypt in Infrastructure).</summary>
public interface IPasswordHasher
{
    /// <summary>Hashes a plaintext password.</summary>
    /// <param name="password">Plaintext password.</param>
    /// <returns>The password hash.</returns>
    string Hash(string password);

    /// <summary>Verifies a plaintext password against a hash.</summary>
    /// <param name="password">Plaintext password.</param>
    /// <param name="hash">Stored hash.</param>
    /// <returns>True when the password matches.</returns>
    bool Verify(string password, string hash);
}

/// <summary>Result of issuing an access token.</summary>
/// <param name="Token">The signed JWT.</param>
/// <param name="ExpiresAtUtc">Expiry instant (UTC).</param>
public sealed record IssuedAccessToken(string Token, DateTimeOffset ExpiresAtUtc);

/// <summary>JWT issuing port (15-minute access tokens).</summary>
public interface IJwtTokenService
{
    /// <summary>Creates a signed access token for a user.</summary>
    /// <param name="userId">User primary key (sub claim).</param>
    /// <param name="email">User email (email claim).</param>
    /// <param name="nowUtc">Issuance instant (UTC).</param>
    /// <returns>The issued token and expiry.</returns>
    IssuedAccessToken CreateAccessToken(Guid userId, string email, DateTimeOffset nowUtc);

    /// <summary>Creates a new opaque refresh token plaintext.</summary>
    /// <returns>The plaintext token (only its hash is stored).</returns>
    string CreateRefreshToken();
}

/// <summary>Object storage port (local filesystem in dev, S3 later).</summary>
public interface IObjectStorage
{
    /// <summary>Saves content under a folder and returns the storage key.</summary>
    /// <param name="folder">Logical folder (e.g. user/item ids).</param>
    /// <param name="fileName">File name to use inside the folder.</param>
    /// <param name="content">Content stream.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The storage key relative to the storage root.</returns>
    Task<string> SaveAsync(string folder, string fileName, Stream content, CancellationToken cancellationToken = default);

    /// <summary>Opens a stored object for reading.</summary>
    /// <param name="key">Storage key.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The stream, or null when missing. Caller disposes it.</returns>
    Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Deletes a stored object when present.</summary>
    /// <param name="key">Storage key.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    Task DeleteAsync(string key, CancellationToken cancellationToken = default);
}

/// <summary>Processed image payloads produced while tagging a scan.</summary>
/// <param name="OriginalJpeg">Resized original photo (JPEG).</param>
/// <param name="CutoutPng">Background-removed cutout (PNG with transparency).</param>
/// <param name="ThumbnailJpeg">Small thumbnail (JPEG).</param>
/// <param name="Width">Original pixel width.</param>
/// <param name="Height">Original pixel height.</param>
public sealed record ProcessedImages(byte[] OriginalJpeg, byte[] CutoutPng, byte[] ThumbnailJpeg, int Width, int Height);

/// <summary>
/// Result of AI tagging one photo. On failure <see cref="ErrorCode"/> is a
/// language-neutral code (e.g. image_too_blurry) and the scan stays free.
/// </summary>
/// <param name="Success">Whether tagging succeeded.</param>
/// <param name="ErrorCode">Language-neutral error code when failed.</param>
/// <param name="Category">Suggested garment category.</param>
/// <param name="Color">Suggested dominant color.</param>
/// <param name="Pattern">Suggested pattern.</param>
/// <param name="Season">Suggested season.</param>
/// <param name="Occasion">Suggested occasion.</param>
/// <param name="Confidence">Overall suggestion confidence (0..1).</param>
/// <param name="Images">Processed images when successful.</param>
public sealed record AiTaggingResult(
    bool Success,
    string? ErrorCode,
    GarmentCategory Category,
    ColorCode Color,
    PatternCode Pattern,
    SeasonCode Season,
    OccasionCode Occasion,
    double Confidence,
    ProcessedImages? Images);

/// <summary>AI tagging/cutout port; a real ML provider replaces the heuristic adapter.</summary>
public interface IAiTaggingService
{
    /// <summary>Analyzes one uploaded photo.</summary>
    /// <param name="image">Raw uploaded image bytes stream.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The tagging result.</returns>
    Task<AiTaggingResult> AnalyzeAsync(Stream image, CancellationToken cancellationToken = default);
}

/// <summary>A one-day weather forecast for a city.</summary>
/// <param name="CityId">City code the forecast belongs to.</param>
/// <param name="Date">Forecast date.</param>
/// <param name="TempMaxC">Daytime high, Celsius.</param>
/// <param name="TempMinC">Nighttime low, Celsius.</param>
/// <param name="ConditionCode">Language-neutral condition (clear, rain, snow...).</param>
/// <param name="Source">Provider identifier (open-meteo or stub fallback).</param>
public sealed record WeatherForecastResult(
    string CityId,
    DateOnly Date,
    double TempMaxC,
    double TempMinC,
    string ConditionCode,
    string Source);

/// <summary>Result of creating a billing checkout session.</summary>
/// <param name="Url">Hosted checkout page URL to redirect the user to.</param>
/// <param name="SessionId">Checkout session id.</param>
public sealed record CheckoutSessionResult(string Url, string SessionId);

/// <summary>Kinds of billing webhook events the app reacts to.</summary>
public enum BillingEventKind
{
    /// <summary>Checkout completed (subscription mode).</summary>
    CheckoutCompleted,

    /// <summary>Subscription became active/trialing or was renewed.</summary>
    SubscriptionActive,

    /// <summary>Subscription ended, was deleted, or stopped paying.</summary>
    SubscriptionEnded,

    /// <summary>Any other event (acknowledged and ignored).</summary>
    Ignored,
}

/// <summary>
/// Provider-neutral billing webhook event mapped by the billing adapter.
/// </summary>
/// <param name="Kind">Mapped event kind.</param>
/// <param name="UserId">User id from checkout metadata, if present.</param>
/// <param name="CustomerId">Billing customer id (cus_...).</param>
/// <param name="SubscriptionId">Billing subscription id (sub_...).</param>
/// <param name="ExpiresAtUtc">Current paid period end, if known.</param>
public sealed record BillingWebhookEvent(
    BillingEventKind Kind,
    string? UserId,
    string? CustomerId,
    string? SubscriptionId,
    DateTimeOffset? ExpiresAtUtc);

/// <summary>
/// Billing provider port (Stripe in Infrastructure). Entitlements stay
/// server-side: the webhook is the source of truth for Premium state.
/// </summary>
public interface IBillingProvider
{
    /// <summary>Gets whether checkout creation is configured.</summary>
    bool IsCheckoutConfigured { get; }

    /// <summary>Gets whether webhook verification is configured.</summary>
    bool IsWebhookConfigured { get; }

    /// <summary>Creates a hosted checkout session for Premium.</summary>
    /// <param name="user">The subscribing user.</param>
    /// <param name="successUrl">Redirect URL after payment.</param>
    /// <param name="cancelUrl">Redirect URL on cancellation.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The checkout session URL and id.</returns>
    Task<CheckoutSessionResult> CreateCheckoutSessionAsync(
        User user,
        string successUrl,
        string cancelUrl,
        CancellationToken cancellationToken = default);

    /// <summary>Verifies a webhook signature and maps the event.</summary>
    /// <param name="payloadJson">Raw request body.</param>
    /// <param name="signatureHeader">Provider signature header.</param>
    /// <returns>The mapped event.</returns>
    BillingWebhookEvent ConstructEvent(string payloadJson, string signatureHeader);

    /// <summary>Gets the current period end of a subscription.</summary>
    /// <param name="subscriptionId">Subscription id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Period end (UTC), or null when unavailable.</returns>
    Task<DateTimeOffset?> GetSubscriptionPeriodEndAsync(
        string subscriptionId,
        CancellationToken cancellationToken = default);
}

/// <summary>Weather provider port (Open-Meteo in dev, no API key needed).</summary>
public interface IWeatherProvider
{
    /// <summary>Gets the forecast for a city and date.</summary>
    /// <param name="city">The city.</param>
    /// <param name="date">Forecast date.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The forecast.</returns>
    Task<WeatherForecastResult> GetForecastAsync(WeatherCity city, DateOnly date, CancellationToken cancellationToken = default);
}
