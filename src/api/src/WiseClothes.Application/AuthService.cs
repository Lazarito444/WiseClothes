using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>Auth configuration supplied by the host composition root.</summary>
/// <param name="RequireInviteCode">Whether registration needs an invite code (invite beta).</param>
/// <param name="DevActivationEnabled">Whether the Development-only Premium activation endpoint works.</param>
public sealed record AuthSettings(bool RequireInviteCode, bool DevActivationEnabled);

/// <summary>
/// Registration, sign-in, rotating refresh tokens, profile, invite codes,
/// and the Development-only Premium activation. Premium entitlements are
/// validated and stored here, server-side, so status syncs across clients.
/// </summary>
public sealed class AuthService
{
    private static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(30);
    private static readonly TimeSpan InviteLifetime = TimeSpan.FromDays(30);

    private readonly IAppDbContext _db;
    private readonly IPasswordHasher _passwords;
    private readonly IJwtTokenService _jwt;
    private readonly IClock _clock;
    private readonly MeterService _meters;
    private readonly AuthSettings _settings;

    /// <summary>Creates the auth service.</summary>
    /// <param name="db">Persistence port.</param>
    /// <param name="passwords">Password hasher port.</param>
    /// <param name="jwt">Token service port.</param>
    /// <param name="clock">Clock port.</param>
    /// <param name="meters">Meter service.</param>
    /// <param name="settings">Auth settings.</param>
    public AuthService(
        IAppDbContext db,
        IPasswordHasher passwords,
        IJwtTokenService jwt,
        IClock clock,
        MeterService meters,
        AuthSettings settings)
    {
        _db = db;
        _passwords = passwords;
        _jwt = jwt;
        _clock = clock;
        _meters = meters;
        _settings = settings;
    }

    /// <summary>Normalizes an email for storage and lookup.</summary>
    /// <param name="email">Raw email.</param>
    /// <returns>Lowercase trimmed email.</returns>
    public static string NormalizeEmail(string? email) => (email ?? string.Empty).Trim().ToLowerInvariant();

    /// <summary>Normalizes a locale to one of en-US, es, pt-BR.</summary>
    /// <param name="locale">Requested locale.</param>
    /// <returns>The canonical locale, or null when unsupported.</returns>
    public static string? NormalizeLocale(string? locale)
    {
        if (string.IsNullOrWhiteSpace(locale))
        {
            return null;
        }

        string value = locale.Trim();
        if (value.StartsWith("en", StringComparison.OrdinalIgnoreCase))
        {
            return "en-US";
        }

        if (value.StartsWith("es", StringComparison.OrdinalIgnoreCase))
        {
            return "es";
        }

        if (value.StartsWith("pt", StringComparison.OrdinalIgnoreCase))
        {
            return "pt-BR";
        }

        return null;
    }

    /// <summary>Registers a new user and issues a token pair.</summary>
    /// <param name="request">Registration data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The auth response.</returns>
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        string email = NormalizeEmail(request.Email);
        if (!IsPlausibleEmail(email))
        {
            throw AppException.Validation(ErrorCodes.InvalidEmail, "A valid email is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
        {
            throw AppException.Validation(ErrorCodes.WeakPassword, "Password must be at least 8 characters.");
        }

        if (string.IsNullOrWhiteSpace(request.DisplayName))
        {
            throw AppException.Validation(ErrorCodes.ValidationFailed, "Display name is required.");
        }

        string locale = NormalizeLocale(request.Locale) ?? "en-US";
        if (!string.IsNullOrWhiteSpace(request.Locale) && NormalizeLocale(request.Locale) is null)
        {
            throw AppException.Validation(ErrorCodes.InvalidLocale, "Unsupported locale.");
        }

        string timeZoneId = string.IsNullOrWhiteSpace(request.TimeZoneId) ? "UTC" : request.TimeZoneId.Trim();
        if (!string.IsNullOrWhiteSpace(request.TimeZoneId) && !MeterWindows.IsKnown(timeZoneId))
        {
            throw AppException.Validation(ErrorCodes.InvalidTimeZone, "Unknown time zone.");
        }

        string? cityId = request.PreferredCityId?.Trim();
        if (!string.IsNullOrWhiteSpace(cityId) && WeatherCities.Find(cityId) is null)
        {
            throw AppException.Validation(ErrorCodes.UnknownCity, "Unknown city.");
        }

        bool emailExists = await _db.Users.AnyAsync(u => u.Email == email, cancellationToken).ConfigureAwait(false);
        if (emailExists)
        {
            throw AppException.Conflict(ErrorCodes.EmailTaken, "An account with this email already exists.");
        }

        InviteCode? invite = null;
        if (_settings.RequireInviteCode)
        {
            string codeHash = HashToken(request.InviteCode ?? string.Empty);
            invite = await _db.InviteCodes.FirstOrDefaultAsync(i => i.CodeHash == codeHash, cancellationToken).ConfigureAwait(false);
            if (invite is null || invite.UseCount >= invite.MaxUses || invite.ExpiresAtUtc <= _clock.UtcNow)
            {
                throw AppException.Validation(ErrorCodes.InvalidInviteCode, "A valid invite code is required.");
            }
        }

        User user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            DisplayName = request.DisplayName.Trim(),
            PasswordHash = _passwords.Hash(request.Password),
            Locale = locale,
            TimeZoneId = timeZoneId,
            PreferredCityId = string.IsNullOrWhiteSpace(cityId) ? null : cityId,
            TemperatureUnit = request.TemperatureUnit ?? TemperatureUnit.Fahrenheit,
            DefaultSizeSystem = request.DefaultSizeSystem ?? SizeSystem.US,
            SubscriptionTier = SubscriptionTier.Free,
            CreatedAtUtc = _clock.UtcNow,
        };
        _db.Users.Add(user);

        if (invite is not null)
        {
            invite.UseCount++;
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return await IssueTokensAsync(user, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Signs in with email and password.</summary>
    /// <param name="request">Credentials.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The auth response.</returns>
    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        string email = NormalizeEmail(request.Email);
        User? user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken).ConfigureAwait(false);
        bool valid = user is not null
            && !user.IsDeleted
            && _passwords.Verify(request.Password ?? string.Empty, user.PasswordHash);
        if (!valid || user is null)
        {
            throw AppException.Unauthorized(ErrorCodes.InvalidCredentials, "Invalid email or password.");
        }

        return await IssueTokensAsync(user, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Rotates a refresh token and issues a fresh pair.</summary>
    /// <param name="request">Current refresh token.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The new auth response.</returns>
    public async Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken = default)
    {
        string hash = HashToken(request.RefreshToken ?? string.Empty);
        RefreshToken? stored = await _db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken)
            .ConfigureAwait(false);
        if (stored is null || stored.RevokedAtUtc is not null || stored.ExpiresAtUtc <= _clock.UtcNow || stored.User is null || stored.User.IsDeleted)
        {
            throw AppException.Unauthorized(ErrorCodes.InvalidRefreshToken, "Refresh token is invalid or expired.");
        }

        stored.RevokedAtUtc = _clock.UtcNow;
        return await IssueTokensAsync(stored.User, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Revokes a refresh token (sign-out). Idempotent.</summary>
    /// <param name="userId">The authenticated user.</param>
    /// <param name="request">Token to revoke.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task LogoutAsync(Guid userId, LogoutRequest request, CancellationToken cancellationToken = default)
    {
        string hash = HashToken(request.RefreshToken ?? string.Empty);
        RefreshToken? stored = await _db.RefreshTokens
            .FirstOrDefaultAsync(t => t.TokenHash == hash && t.UserId == userId, cancellationToken)
            .ConfigureAwait(false);
        if (stored is not null && stored.RevokedAtUtc is null)
        {
            stored.RevokedAtUtc = _clock.UtcNow;
            await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Loads a user or throws not_found.</summary>
    /// <param name="userId">User id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The user.</returns>
    public async Task<User> GetUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        User? user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted, cancellationToken).ConfigureAwait(false);
        if (user is null)
        {
            throw AppException.NotFound(ErrorCodes.NotFound, "User not found.");
        }

        return user;
    }

    /// <summary>Gets the profile DTO with meters.</summary>
    /// <param name="user">The user.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The profile.</returns>
    public async Task<UserProfile> GetProfileAsync(User user, CancellationToken cancellationToken = default)
    {
        MeterSummary meters = await _meters.GetSummaryAsync(user, cancellationToken).ConfigureAwait(false);
        return ToProfile(user, meters);
    }

    /// <summary>Updates profile fields; null means unchanged.</summary>
    /// <param name="user">The user.</param>
    /// <param name="request">Fields to update.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated profile.</returns>
    public async Task<UserProfile> UpdateProfileAsync(User user, UpdateProfileRequest request, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(request.DisplayName))
        {
            user.DisplayName = request.DisplayName.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.Locale))
        {
            string? locale = NormalizeLocale(request.Locale);
            if (locale is null)
            {
                throw AppException.Validation(ErrorCodes.InvalidLocale, "Unsupported locale.");
            }

            user.Locale = locale;
        }

        if (!string.IsNullOrWhiteSpace(request.TimeZoneId))
        {
            string tz = request.TimeZoneId.Trim();
            if (!MeterWindows.IsKnown(tz))
            {
                throw AppException.Validation(ErrorCodes.InvalidTimeZone, "Unknown time zone.");
            }

            user.TimeZoneId = tz;
        }

        if (request.PreferredCityId is not null)
        {
            string cityId = request.PreferredCityId.Trim();
            if (cityId.Length == 0)
            {
                user.PreferredCityId = null;
            }
            else if (WeatherCities.Find(cityId) is null)
            {
                throw AppException.Validation(ErrorCodes.UnknownCity, "Unknown city.");
            }
            else
            {
                user.PreferredCityId = cityId;
            }
        }

        if (request.TemperatureUnit.HasValue)
        {
            user.TemperatureUnit = request.TemperatureUnit.Value;
        }

        if (request.DefaultSizeSystem.HasValue)
        {
            user.DefaultSizeSystem = request.DefaultSizeSystem.Value;
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return await GetProfileAsync(user, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Creates a single-use invite code for the beta.</summary>
    /// <param name="userId">The inviting user.</param>
    /// <param name="maxUses">Maximum redemptions (1..20).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The plaintext code (returned only once).</returns>
    public async Task<InviteCodeResponse> CreateInviteCodeAsync(Guid userId, int maxUses, CancellationToken cancellationToken = default)
    {
        int uses = Math.Clamp(maxUses, 1, 20);
        string code = "WC-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(6));
        InviteCode invite = new InviteCode
        {
            Id = Guid.NewGuid(),
            CreatedByUserId = userId,
            CodeHash = HashToken(code),
            MaxUses = uses,
            ExpiresAtUtc = _clock.UtcNow.Add(InviteLifetime),
            CreatedAtUtc = _clock.UtcNow,
        };
        _db.InviteCodes.Add(invite);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return new InviteCodeResponse(code, invite.ExpiresAtUtc);
    }

    /// <summary>
    /// Development-only Premium activation (30-day pass). Disabled unless
    /// the host enabled it (Development default); production billing uses a
    /// payment webhook that sets the same entitlement fields.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated profile.</returns>
    public async Task<UserProfile> ActivatePremiumDevAsync(User user, CancellationToken cancellationToken = default)
    {
        if (!_settings.DevActivationEnabled)
        {
            throw new AppException(ErrorCodes.BillingNotConfigured, 501, "Billing is not configured in this environment.");
        }

        user.SubscriptionTier = SubscriptionTier.Premium;
        user.PremiumExpiresAtUtc = _clock.UtcNow.AddDays(30);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return await GetProfileAsync(user, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Computes the SHA-256 hex hash of a token/code.</summary>
    /// <param name="value">Plaintext value.</param>
    /// <returns>Lowercase hex hash.</returns>
    public static string HashToken(string value)
    {
        byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private async Task<AuthResponse> IssueTokensAsync(User user, CancellationToken cancellationToken)
    {
        DateTimeOffset now = _clock.UtcNow;
        IssuedAccessToken access = _jwt.CreateAccessToken(user.Id, user.Email, now);
        string refreshPlaintext = _jwt.CreateRefreshToken();
        RefreshToken refresh = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = HashToken(refreshPlaintext),
            ExpiresAtUtc = now.Add(RefreshTokenLifetime),
            CreatedAtUtc = now,
        };
        _db.RefreshTokens.Add(refresh);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        UserProfile profile = await GetProfileAsync(user, cancellationToken).ConfigureAwait(false);
        return new AuthResponse(access.Token, refreshPlaintext, access.ExpiresAtUtc, profile);
    }

    private static UserProfile ToProfile(User user, MeterSummary meters) => new UserProfile(
        user.Id,
        user.Email,
        user.DisplayName,
        user.Locale,
        user.TimeZoneId,
        user.PreferredCityId,
        user.TemperatureUnit,
        user.DefaultSizeSystem,
        user.SubscriptionTier,
        user.PremiumExpiresAtUtc,
        meters);

    private static bool IsPlausibleEmail(string email)
    {
        int at = email.IndexOf('@');
        return email.Length >= 5 && at > 0 && at < email.Length - 3 && email.Contains('.', StringComparison.Ordinal);
    }
}
