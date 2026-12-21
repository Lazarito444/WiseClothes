namespace WiseClothes.Application;

/// <summary>
/// Application error carrying a language-neutral <see cref="Code"/> that
/// clients localize, plus the HTTP status the API should return.
/// </summary>
public sealed class AppException : Exception
{
    /// <summary>Creates an application error.</summary>
    /// <param name="code">Language-neutral error code.</param>
    /// <param name="statusCode">HTTP status code.</param>
    /// <param name="message">Developer-facing English detail (not localized in clients).</param>
    public AppException(string code, int statusCode, string message)
        : base(message)
    {
        Code = code;
        StatusCode = statusCode;
    }

    /// <summary>Gets the language-neutral error code.</summary>
    public string Code { get; }

    /// <summary>Gets the HTTP status code.</summary>
    public int StatusCode { get; }

    /// <summary>Creates a 400 validation error.</summary>
    /// <param name="code">Language-neutral code.</param>
    /// <param name="message">Developer detail.</param>
    /// <returns>The exception.</returns>
    public static AppException Validation(string code, string message) => new AppException(code, 400, message);

    /// <summary>Creates a 404 error.</summary>
    /// <param name="code">Language-neutral code.</param>
    /// <param name="message">Developer detail.</param>
    /// <returns>The exception.</returns>
    public static AppException NotFound(string code, string message) => new AppException(code, 404, message);

    /// <summary>Creates a 409 conflict error.</summary>
    /// <param name="code">Language-neutral code.</param>
    /// <param name="message">Developer detail.</param>
    /// <returns>The exception.</returns>
    public static AppException Conflict(string code, string message) => new AppException(code, 409, message);

    /// <summary>Creates a 429 meter-limit error.</summary>
    /// <param name="code">Language-neutral code.</param>
    /// <param name="message">Developer detail.</param>
    /// <returns>The exception.</returns>
    public static AppException TooManyRequests(string code, string message) => new AppException(code, 429, message);

    /// <summary>Creates a 401 error.</summary>
    /// <param name="code">Language-neutral code.</param>
    /// <param name="message">Developer detail.</param>
    /// <returns>The exception.</returns>
    public static AppException Unauthorized(string code, string message) => new AppException(code, 401, message);
}

/// <summary>Well-known language-neutral error codes returned by the API.</summary>
public static class ErrorCodes
{
    /// <summary>Email already registered.</summary>
    public const string EmailTaken = "email_taken";

    /// <summary>Invalid credentials.</summary>
    public const string InvalidCredentials = "invalid_credentials";

    /// <summary>Invalid or revoked refresh token.</summary>
    public const string InvalidRefreshToken = "invalid_refresh_token";

    /// <summary>Invite code missing or invalid.</summary>
    public const string InvalidInviteCode = "invalid_invite_code";

    /// <summary>Malformed email address.</summary>
    public const string InvalidEmail = "invalid_email";

    /// <summary>Password too short.</summary>
    public const string WeakPassword = "weak_password";

    /// <summary>Unsupported locale.</summary>
    public const string InvalidLocale = "invalid_locale";

    /// <summary>Unknown time zone id.</summary>
    public const string InvalidTimeZone = "invalid_time_zone";

    /// <summary>Unknown city id.</summary>
    public const string UnknownCity = "unknown_city";

    /// <summary>Resource not found (or not owned).</summary>
    public const string NotFound = "not_found";

    /// <summary>Validation failed.</summary>
    public const string ValidationFailed = "validation_failed";

    /// <summary>Closet is at the 300-item limit.</summary>
    public const string ClosetFull = "closet_full";

    /// <summary>Monthly scan meter exhausted.</summary>
    public const string ScanLimitReached = "scan_limit_reached";

    /// <summary>Weekly/free generation meter exhausted.</summary>
    public const string GenerationLimitReached = "generation_limit_reached";

    /// <summary>Closet lacks items for the requested slots.</summary>
    public const string ClosetIncomplete = "closet_incomplete";

    /// <summary>Uploaded file is not a supported image.</summary>
    public const string InvalidImage = "invalid_image";

    /// <summary>Uploaded file exceeds the size limit.</summary>
    public const string ImageTooLarge = "image_too_large";

    /// <summary>Billing is not configured in this environment.</summary>
    public const string BillingNotConfigured = "billing_not_configured";

    /// <summary>Billing webhook signature verification failed.</summary>
    public const string BillingInvalidSignature = "billing_invalid_signature";
}

/// <summary>
/// Local-time meter windows. Weekly meters reset Monday 00:00 in the user's
/// time zone; monthly meters use the user's local month.
/// </summary>
public static class MeterWindows
{
    /// <summary>Resolves a time zone id, falling back to UTC for unknown ids.</summary>
    /// <param name="timeZoneId">IANA id or null.</param>
    /// <returns>The resolved zone.</returns>
    public static TimeZoneInfo Resolve(string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId) || string.Equals(timeZoneId, "UTC", StringComparison.OrdinalIgnoreCase))
        {
            return TimeZoneInfo.Utc;
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }

    /// <summary>Gets whether a zone id is known to this runtime.</summary>
    /// <param name="timeZoneId">IANA id.</param>
    /// <returns>True when resolvable.</returns>
    public static bool IsKnown(string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            return false;
        }

        try
        {
            _ = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            return true;
        }
        catch (TimeZoneNotFoundException)
        {
            return false;
        }
        catch (InvalidTimeZoneException)
        {
            return false;
        }
    }

    /// <summary>Computes the UTC window of the user's current local month.</summary>
    /// <param name="nowUtc">Current instant.</param>
    /// <param name="zone">User zone.</param>
    /// <returns>Start (inclusive) and end (exclusive) in UTC.</returns>
    public static (DateTimeOffset StartUtc, DateTimeOffset EndUtc) ForLocalMonth(DateTimeOffset nowUtc, TimeZoneInfo zone)
    {
        DateTime local = TimeZoneInfo.ConvertTime(nowUtc, zone).DateTime;
        DateTime startLocal = new DateTime(local.Year, local.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);
        DateTime endLocal = startLocal.AddMonths(1);
        return (AsUtc(startLocal, zone), AsUtc(endLocal, zone));
    }

    /// <summary>Computes the UTC window of the user's current local week (Monday start).</summary>
    /// <param name="nowUtc">Current instant.</param>
    /// <param name="zone">User zone.</param>
    /// <returns>Start (inclusive) and end (exclusive) in UTC.</returns>
    public static (DateTimeOffset StartUtc, DateTimeOffset EndUtc) ForLocalWeek(DateTimeOffset nowUtc, TimeZoneInfo zone)
    {
        DateTime local = TimeZoneInfo.ConvertTime(nowUtc, zone).DateTime;
        int daysSinceMonday = ((int)local.DayOfWeek + 6) % 7;
        DateTime startLocal = new DateTime(local.Year, local.Month, local.Day, 0, 0, 0, DateTimeKind.Unspecified).AddDays(-daysSinceMonday);
        DateTime endLocal = startLocal.AddDays(7);
        return (AsUtc(startLocal, zone), AsUtc(endLocal, zone));
    }

    private static DateTimeOffset AsUtc(DateTime localUnspecified, TimeZoneInfo zone)
    {
        DateTime utc = TimeZoneInfo.ConvertTimeToUtc(localUnspecified, zone);
        return new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc));
    }
}

/// <summary>Default <see cref="IClock"/> backed by the system clock.</summary>
public sealed class SystemClock : IClock
{
    /// <summary>Gets the current UTC instant.</summary>
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
