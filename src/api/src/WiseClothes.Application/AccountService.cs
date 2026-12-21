using Microsoft.EntityFrameworkCore;
using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>
/// Privacy operations on the caller's own account: data export (portability)
/// and account deletion (erasure). Deletion is a soft delete that also
/// revokes every refresh token and anonymizes the email so the address can
/// register again.
/// </summary>
public sealed class AccountService
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;
    private readonly IPasswordHasher _passwords;

    /// <summary>Creates the account service.</summary>
    /// <param name="db">Persistence port.</param>
    /// <param name="clock">Clock port.</param>
    /// <param name="passwords">Password hasher port.</param>
    public AccountService(IAppDbContext db, IClock clock, IPasswordHasher passwords)
    {
        _db = db;
        _clock = clock;
        _passwords = passwords;
    }

    /// <summary>
    /// Exports everything stored about the user as one JSON-serializable
    /// document (profile, closet, outfits, calendar, community, usage).
    /// Never includes the password hash. Binary images are referenced by
    /// storage key, not embedded.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The export document.</returns>
    public async Task<Dictionary<string, object?>> ExportAsync(User user, CancellationToken cancellationToken = default)
    {
        List<ClosetItem> items = await _db.ClosetItems
            .Include(i => i.Images)
            .Where(i => i.UserId == user.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        List<Outfit> outfits = await _db.Outfits
            .Include(o => o.Items)
            .Where(o => o.UserId == user.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        List<CalendarEntry> entries = await _db.CalendarEntries
            .Where(e => e.UserId == user.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        List<CommunityPost> posts = await _db.CommunityPosts
            .Where(p => p.UserId == user.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        List<ScanUsageEvent> scans = await _db.ScanUsageEvents
            .Where(e => e.UserId == user.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        List<GenerationUsageEvent> generations = await _db.GenerationUsageEvents
            .Where(e => e.UserId == user.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return new Dictionary<string, object?>
        {
            ["exportedAtUtc"] = _clock.UtcNow,
            ["schemaVersion"] = 1,
            ["profile"] = new Dictionary<string, object?>
            {
                ["id"] = user.Id,
                ["email"] = user.Email,
                ["displayName"] = user.DisplayName,
                ["locale"] = user.Locale,
                ["timeZoneId"] = user.TimeZoneId,
                ["preferredCityId"] = user.PreferredCityId,
                ["temperatureUnit"] = user.TemperatureUnit.ToString(),
                ["defaultSizeSystem"] = user.DefaultSizeSystem.ToString(),
                ["subscriptionTier"] = user.SubscriptionTier.ToString(),
                ["premiumExpiresAtUtc"] = user.PremiumExpiresAtUtc,
                ["createdAtUtc"] = user.CreatedAtUtc,
            },
            ["closetItems"] = items.Select(i => new Dictionary<string, object?>
            {
                ["id"] = i.Id,
                ["category"] = i.Category.ToString(),
                ["color"] = i.Color.ToString(),
                ["pattern"] = i.Pattern.ToString(),
                ["season"] = i.Season.ToString(),
                ["occasions"] = i.GetOccasions().Select(o => o.ToString()).ToList(),
                ["fit"] = i.Fit.ToString(),
                ["sizeLabel"] = i.SizeLabel,
                ["sizeSystem"] = i.SizeSystem.ToString(),
                ["brand"] = i.Brand,
                ["notes"] = i.Notes,
                ["hasUnconfirmedTags"] = i.HasUnconfirmedTags,
                ["isDeleted"] = i.IsDeleted,
                ["createdAtUtc"] = i.CreatedAtUtc,
                ["images"] = i.Images.Select(img => new Dictionary<string, object?>
                {
                    ["role"] = img.Role.ToString(),
                    ["storageKey"] = img.StorageKey,
                    ["contentType"] = img.ContentType,
                }).ToList(),
            }).ToList(),
            ["outfits"] = outfits.Select(o => new Dictionary<string, object?>
            {
                ["id"] = o.Id,
                ["title"] = o.Title,
                ["source"] = o.Source.ToString(),
                ["occasion"] = o.Occasion.ToString(),
                ["season"] = o.Season.ToString(),
                ["weatherCityId"] = o.WeatherCityId,
                ["weatherDate"] = o.WeatherDate,
                ["weatherTempMaxC"] = o.WeatherTempMaxC,
                ["weatherCondition"] = o.WeatherCondition,
                ["isDeleted"] = o.IsDeleted,
                ["createdAtUtc"] = o.CreatedAtUtc,
                ["items"] = o.Items.Select(oi => new Dictionary<string, object?>
                {
                    ["closetItemId"] = oi.ClosetItemId,
                    ["slot"] = oi.Slot.ToString(),
                }).ToList(),
            }).ToList(),
            ["calendarEntries"] = entries.Select(e => new Dictionary<string, object?>
            {
                ["id"] = e.Id,
                ["outfitId"] = e.OutfitId,
                ["date"] = e.Date,
                ["kind"] = e.Kind.ToString(),
                ["notes"] = e.Notes,
                ["weatherCityId"] = e.WeatherCityId,
                ["weatherTempMaxC"] = e.WeatherTempMaxC,
                ["weatherCondition"] = e.WeatherCondition,
            }).ToList(),
            ["communityPosts"] = posts.Select(p => new Dictionary<string, object?>
            {
                ["id"] = p.Id,
                ["outfitId"] = p.OutfitId,
                ["caption"] = p.Caption,
                ["isPublished"] = p.IsPublished,
                ["createdAtUtc"] = p.CreatedAtUtc,
            }).ToList(),
            ["usage"] = new Dictionary<string, object?>
            {
                ["successfulScans"] = scans.Count,
                ["generatedOutfits"] = generations.Count,
            },
        };
    }

    /// <summary>
    /// Deletes the account after re-authenticating: soft-deletes the user,
    /// revokes all refresh tokens, and scrambles the stored email so the
    /// address can register again. Item/outfit rows are retained (soft
    /// deleted) for referential integrity; community posts are unpublished.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="request">Password confirmation.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task DeleteAsync(User user, DeleteAccountRequest request, CancellationToken cancellationToken = default)
    {
        if (!_passwords.Verify(request.Password ?? string.Empty, user.PasswordHash))
        {
            throw AppException.Unauthorized(ErrorCodes.InvalidCredentials, "Invalid email or password.");
        }

        DateTimeOffset now = _clock.UtcNow;
        user.IsDeleted = true;
        user.Email = $"deleted-{user.Id:N}@deleted.invalid";
        user.DisplayName = "Deleted account";
        user.PreferredCityId = null;
        user.StripeCustomerId = null;
        user.StripeSubscriptionId = null;
        user.SubscriptionTier = SubscriptionTier.Free;
        user.PremiumExpiresAtUtc = null;

        List<RefreshToken> tokens = await _db.RefreshTokens
            .Where(t => t.UserId == user.Id && t.RevokedAtUtc == null)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        foreach (RefreshToken token in tokens)
        {
            token.RevokedAtUtc = now;
        }

        List<CommunityPost> posts = await _db.CommunityPosts
            .Where(p => p.UserId == user.Id && p.IsPublished)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        foreach (CommunityPost post in posts)
        {
            post.IsPublished = false;
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
