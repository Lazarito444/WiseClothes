namespace WiseClothes.Application;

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

    /// <summary>Emailed action token is unknown, expired, or already used.</summary>
    public const string InvalidActionToken = "invalid_action_token";
}
