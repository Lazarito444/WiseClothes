using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>Usage meter snapshot for one user, evaluated now.</summary>
/// <param name="ScansUsedThisMonth">Successfully tagged scans this local month.</param>
/// <param name="ScansLimitPerMonth">Monthly scan limit (300).</param>
/// <param name="ClosetItemCount">Current closet size.</param>
/// <param name="ClosetLimit">Closet limit (300).</param>
/// <param name="GenerationsUsedThisWeek">Generated outfits shown this local week.</param>
/// <param name="GenerationsLimitThisWeek">Weekly generation limit, or -1 for unlimited.</param>
/// <param name="IsPremium">Whether Premium is currently effective.</param>
public sealed record MeterSummary(
    int ScansUsedThisMonth,
    int ScansLimitPerMonth,
    int ClosetItemCount,
    int ClosetLimit,
    int GenerationsUsedThisWeek,
    int GenerationsLimitThisWeek,
    bool IsPremium);

/// <summary>Public user profile returned by the API.</summary>
/// <param name="Id">User id.</param>
/// <param name="Email">Email.</param>
/// <param name="DisplayName">Display name.</param>
/// <param name="Locale">Locale code (en-US, es, pt-BR).</param>
/// <param name="TimeZoneId">IANA time zone id.</param>
/// <param name="PreferredCityId">Preferred weather city id, if any.</param>
/// <param name="TemperatureUnit">Temperature unit preference.</param>
/// <param name="DefaultSizeSystem">Default size system.</param>
/// <param name="SubscriptionTier">Server-validated tier.</param>
/// <param name="PremiumExpiresAtUtc">Premium expiry, if time-boxed.</param>
/// <param name="Meters">Current meter snapshot.</param>
public sealed record UserProfile(
    Guid Id,
    string Email,
    string DisplayName,
    string Locale,
    string TimeZoneId,
    string? PreferredCityId,
    TemperatureUnit TemperatureUnit,
    SizeSystem DefaultSizeSystem,
    SubscriptionTier SubscriptionTier,
    DateTimeOffset? PremiumExpiresAtUtc,
    MeterSummary Meters);

/// <summary>Account registration request.</summary>
/// <param name="Email">Email address.</param>
/// <param name="Password">Password (minimum 8 characters).</param>
/// <param name="DisplayName">Display name.</param>
/// <param name="Locale">Locale code; defaults to en-US.</param>
/// <param name="TimeZoneId">IANA time zone id; defaults to UTC.</param>
/// <param name="PreferredCityId">Optional weather city id.</param>
/// <param name="TemperatureUnit">Optional unit preference.</param>
/// <param name="DefaultSizeSystem">Optional default size system.</param>
/// <param name="InviteCode">Invite code when registration is invite-gated.</param>
public sealed record RegisterRequest(
    string Email,
    string Password,
    string DisplayName,
    string? Locale = null,
    string? TimeZoneId = null,
    string? PreferredCityId = null,
    TemperatureUnit? TemperatureUnit = null,
    SizeSystem? DefaultSizeSystem = null,
    string? InviteCode = null);

/// <summary>Sign-in request.</summary>
/// <param name="Email">Email address.</param>
/// <param name="Password">Password.</param>
public sealed record LoginRequest(string Email, string Password);

/// <summary>Refresh-token rotation request.</summary>
/// <param name="RefreshToken">Current refresh token plaintext.</param>
public sealed record RefreshRequest(string RefreshToken);

/// <summary>Logout request.</summary>
/// <param name="RefreshToken">Refresh token to revoke.</param>
public sealed record LogoutRequest(string RefreshToken);

/// <summary>Token pair returned by auth endpoints.</summary>
/// <param name="AccessToken">Short-lived JWT (15 minutes).</param>
/// <param name="RefreshToken">Rotating refresh token.</param>
/// <param name="ExpiresAtUtc">Access token expiry (UTC).</param>
/// <param name="User">The authenticated profile.</param>
public sealed record AuthResponse(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset ExpiresAtUtc,
    UserProfile User);

/// <summary>Profile update; null fields stay unchanged.</summary>
/// <param name="DisplayName">New display name.</param>
/// <param name="Locale">New locale.</param>
/// <param name="TimeZoneId">New IANA zone.</param>
/// <param name="PreferredCityId">New preferred city (empty clears it).</param>
/// <param name="TemperatureUnit">New unit preference.</param>
/// <param name="DefaultSizeSystem">New default size system.</param>
public sealed record UpdateProfileRequest(
    string? DisplayName = null,
    string? Locale = null,
    string? TimeZoneId = null,
    string? PreferredCityId = null,
    TemperatureUnit? TemperatureUnit = null,
    SizeSystem? DefaultSizeSystem = null);

/// <summary>Created invite code (plaintext returned once).</summary>
/// <param name="Code">Plaintext invite code.</param>
/// <param name="ExpiresAtUtc">Expiry (UTC).</param>
public sealed record InviteCodeResponse(string Code, DateTimeOffset ExpiresAtUtc);

/// <summary>One stored image of a closet item.</summary>
/// <param name="Id">Image id.</param>
/// <param name="Role">original, cutout, or thumbnail.</param>
/// <param name="Url">Authenticated (or community-visible) image URL.</param>
/// <param name="Width">Pixel width, if known.</param>
/// <param name="Height">Pixel height, if known.</param>
public sealed record ItemImageDto(Guid Id, string Role, string Url, int? Width, int? Height);

/// <summary>A closet item with confirmed/suggested tags and image URLs.</summary>
/// <param name="Id">Item id.</param>
/// <param name="Category">Garment category code.</param>
/// <param name="Color">Color code.</param>
/// <param name="Pattern">Pattern code.</param>
/// <param name="Season">Season code.</param>
/// <param name="Occasions">Occasion codes.</param>
/// <param name="Fit">Fit code.</param>
/// <param name="SizeLabel">Size label, if any.</param>
/// <param name="SizeSystem">Size system.</param>
/// <param name="Brand">Brand, if any.</param>
/// <param name="Notes">Notes, if any.</param>
/// <param name="HasUnconfirmedTags">True while AI tags await confirm/correct.</param>
/// <param name="Images">Stored images.</param>
/// <param name="CreatedAtUtc">Creation instant.</param>
public sealed record ClosetItemDto(
    Guid Id,
    GarmentCategory Category,
    ColorCode Color,
    PatternCode Pattern,
    SeasonCode Season,
    IReadOnlyList<OccasionCode> Occasions,
    FitCode Fit,
    string? SizeLabel,
    SizeSystem SizeSystem,
    string? Brand,
    string? Notes,
    bool HasUnconfirmedTags,
    IReadOnlyList<ItemImageDto> Images,
    DateTimeOffset CreatedAtUtc);

/// <summary>Tag set confirmed/corrected by the user after a scan (or manual entry).</summary>
/// <param name="Category">Garment category.</param>
/// <param name="Color">Color.</param>
/// <param name="Pattern">Pattern.</param>
/// <param name="Season">Season.</param>
/// <param name="Occasions">Occasions (at least one).</param>
/// <param name="Fit">Fit.</param>
/// <param name="SizeLabel">Optional size label.</param>
/// <param name="SizeSystem">Size system.</param>
/// <param name="Brand">Optional brand.</param>
/// <param name="Notes">Optional notes.</param>
public sealed record ItemTagsRequest(
    GarmentCategory Category,
    ColorCode Color,
    PatternCode Pattern,
    SeasonCode Season,
    IReadOnlyList<OccasionCode> Occasions,
    FitCode Fit,
    string? SizeLabel = null,
    SizeSystem SizeSystem = SizeSystem.US,
    string? Brand = null,
    string? Notes = null);

/// <summary>Closet list filter.</summary>
/// <param name="Category">Optional category filter.</param>
/// <param name="Occasion">Optional occasion filter.</param>
/// <param name="UnconfirmedOnly">Only items awaiting tag confirmation.</param>
/// <param name="Page">1-based page.</param>
/// <param name="PageSize">Page size (max 200).</param>
public sealed record ClosetListQuery(
    GarmentCategory? Category = null,
    OccasionCode? Occasion = null,
    bool UnconfirmedOnly = false,
    int Page = 1,
    int PageSize = 50);

/// <summary>Accepted scan result; poll the scan job for tags (async by design).</summary>
/// <param name="ScanJobId">Scan job id.</param>
/// <param name="ClosetItemId">Placeholder item id.</param>
/// <param name="Status">Current scan status code.</param>
public sealed record ScanCreatedResponse(Guid ScanJobId, Guid ClosetItemId, string Status);

/// <summary>Scan job status with the tagged item once ready.</summary>
/// <param name="ScanJobId">Scan job id.</param>
/// <param name="Status">Pending, Processing, Tagged, NeedsRetake, or Failed.</param>
/// <param name="ErrorCode">Language-neutral retake/error code, if any.</param>
/// <param name="Item">The tagged item when ready.</param>
public sealed record ScanStatusResponse(Guid ScanJobId, string Status, string? ErrorCode, ClosetItemDto? Item);

/// <summary>One item placed in an outfit.</summary>
/// <param name="OutfitItemId">Membership id (used for swaps).</param>
/// <param name="ClosetItemId">Item id.</param>
/// <param name="Slot">Garment slot.</param>
/// <param name="Category">Item category.</param>
/// <param name="Color">Item color.</param>
/// <param name="CutoutUrl">Cutout image URL.</param>
/// <param name="ThumbnailUrl">Thumbnail URL.</param>
/// <param name="HasUnconfirmedTags">Whether tags await confirmation.</param>
public sealed record OutfitItemDto(
    Guid OutfitItemId,
    Guid ClosetItemId,
    GarmentCategory Slot,
    GarmentCategory Category,
    ColorCode Color,
    string? CutoutUrl,
    string? ThumbnailUrl,
    bool HasUnconfirmedTags);

/// <summary>An outfit with its items and weather snapshot, if any.</summary>
/// <param name="Id">Outfit id.</param>
/// <param name="Title">Title, if any.</param>
/// <param name="Source">AiGenerated, Manual, or CommunityRecreated.</param>
/// <param name="Occasion">Occasion.</param>
/// <param name="Season">Season.</param>
/// <param name="WeatherCityId">Snapshot city, if any.</param>
/// <param name="WeatherDate">Snapshot date, if any.</param>
/// <param name="WeatherTempMaxC">Snapshot daytime high Celsius, if any.</param>
/// <param name="WeatherCondition">Snapshot condition code, if any.</param>
/// <param name="Items">Outfit items.</param>
/// <param name="CreatedAtUtc">Creation instant.</param>
public sealed record OutfitDto(
    Guid Id,
    string? Title,
    OutfitSource Source,
    OccasionCode Occasion,
    SeasonCode Season,
    string? WeatherCityId,
    DateOnly? WeatherDate,
    double? WeatherTempMaxC,
    string? WeatherCondition,
    IReadOnlyList<OutfitItemDto> Items,
    DateTimeOffset CreatedAtUtc);

/// <summary>One item selection in the manual builder.</summary>
/// <param name="ClosetItemId">Closet item id.</param>
/// <param name="Slot">Garment slot.</param>
public sealed record OutfitItemSelection(Guid ClosetItemId, GarmentCategory Slot);

/// <summary>Manual outfit creation request (free, unmetered).</summary>
/// <param name="Items">Selected items.</param>
/// <param name="Occasion">Occasion.</param>
/// <param name="Season">Season.</param>
/// <param name="Title">Optional title.</param>
public sealed record CreateOutfitRequest(
    IReadOnlyList<OutfitItemSelection> Items,
    OccasionCode Occasion = OccasionCode.Casual,
    SeasonCode Season = SeasonCode.AllSeason,
    string? Title = null);

/// <summary>Outfit generation request; each outfit shown counts once.</summary>
/// <param name="Occasion">Target occasion.</param>
/// <param name="Date">Planned date for weather/season (defaults to today UTC).</param>
/// <param name="CityId">Weather city (defaults to the user's preferred city).</param>
/// <param name="Count">Number of outfits to show (1..5, default 3).</param>
public sealed record GenerateOutfitsRequest(
    OccasionCode Occasion = OccasionCode.Casual,
    DateOnly? Date = null,
    string? CityId = null,
    int Count = 3);

/// <summary>Generator result plus the weather used and remaining meter.</summary>
/// <param name="Outfits">Generated outfits (each counted).</param>
/// <param name="Weather">Weather snapshot used, if a city/date applied.</param>
/// <param name="Meters">Meter snapshot after counting.</param>
public sealed record GenerateOutfitsResponse(
    IReadOnlyList<OutfitDto> Outfits,
    WeatherForecastResult? Weather,
    MeterSummary Meters);

/// <summary>Swap one outfit item for another closet item (free).</summary>
/// <param name="OutfitItemId">Membership to replace.</param>
/// <param name="NewClosetItemId">Replacement item id.</param>
public sealed record SwapOutfitItemRequest(Guid OutfitItemId, Guid NewClosetItemId);

/// <summary>Add an item to an outfit (free).</summary>
/// <param name="ClosetItemId">Item id.</param>
/// <param name="Slot">Garment slot.</param>
public sealed record AddOutfitItemRequest(Guid ClosetItemId, GarmentCategory Slot);

/// <summary>A calendar day entry with its outfit.</summary>
/// <param name="Id">Entry id.</param>
/// <param name="Date">Calendar date.</param>
/// <param name="Kind">Planned or Worn.</param>
/// <param name="Notes">Notes, if any.</param>
/// <param name="WeatherCityId">Snapshot city, if any.</param>
/// <param name="WeatherTempMaxC">Snapshot high Celsius, if any.</param>
/// <param name="WeatherCondition">Snapshot condition, if any.</param>
/// <param name="Outfit">The outfit for that day.</param>
public sealed record CalendarEntryDto(
    Guid Id,
    DateOnly Date,
    CalendarEntryKind Kind,
    string? Notes,
    string? WeatherCityId,
    double? WeatherTempMaxC,
    string? WeatherCondition,
    OutfitDto Outfit);

/// <summary>Create a calendar entry (weather is snapshotted now).</summary>
/// <param name="OutfitId">Outfit id.</param>
/// <param name="Date">Calendar date.</param>
/// <param name="Kind">Planned (default) or Worn.</param>
/// <param name="Notes">Optional notes.</param>
/// <param name="CityId">Weather city (defaults to preferred city).</param>
public sealed record CreateCalendarEntryRequest(
    Guid OutfitId,
    DateOnly Date,
    CalendarEntryKind Kind = CalendarEntryKind.Planned,
    string? Notes = null,
    string? CityId = null);

/// <summary>Update a calendar entry; null fields stay unchanged.</summary>
/// <param name="OutfitId">New outfit id.</param>
/// <param name="Date">New date.</param>
/// <param name="Kind">New kind.</param>
/// <param name="Notes">New notes.</param>
/// <param name="CityId">City to re-snapshot weather from.</param>
public sealed record UpdateCalendarEntryRequest(
    Guid? OutfitId = null,
    DateOnly? Date = null,
    CalendarEntryKind? Kind = null,
    string? Notes = null,
    string? CityId = null);

/// <summary>A community feed post (cutouts only, never room photos).</summary>
/// <param name="Id">Post id.</param>
/// <param name="AuthorUserId">Author id.</param>
/// <param name="AuthorDisplayName">Author display name.</param>
/// <param name="Caption">Caption, if any.</param>
/// <param name="Outfit">Published outfit with cutout URLs.</param>
/// <param name="LikeCount">Like count.</param>
public sealed record CommunityPostDto(
    Guid Id,
    Guid AuthorUserId,
    string AuthorDisplayName,
    string? Caption,
    OutfitDto Outfit,
    int LikeCount);

/// <summary>Publish an outfit to the community feed.</summary>
/// <param name="OutfitId">Outfit to publish.</param>
/// <param name="Caption">Optional caption.</param>
public sealed record PublishPostRequest(Guid OutfitId, string? Caption = null);

/// <summary>Like/save toggle result.</summary>
/// <param name="Active">Whether the like/save is now active.</param>
/// <param name="Count">Total like (or save) count for the post.</param>
public sealed record ToggleResponse(bool Active, int Count);

/// <summary>Recreation result: the new outfit plus slots with no closet match.</summary>
/// <param name="Outfit">Recreated outfit from the caller's closet.</param>
/// <param name="UnmatchedSlots">Slots that could not be matched.</param>
public sealed record RecreateResponse(OutfitDto Outfit, IReadOnlyList<GarmentCategory> UnmatchedSlots);

/// <summary>A selectable weather city.</summary>
/// <param name="Id">City code.</param>
/// <param name="Name">City name.</param>
/// <param name="CountryCode">Country code.</param>
/// <param name="Latitude">Latitude.</param>
/// <param name="Longitude">Longitude.</param>
/// <param name="TimeZoneId">IANA zone.</param>
public sealed record WeatherCityDto(string Id, string Name, string CountryCode, double Latitude, double Longitude, string TimeZoneId);

/// <summary>Paged result envelope.</summary>
/// <typeparam name="T">Item type.</typeparam>
/// <param name="Items">Page items.</param>
/// <param name="Page">Current page (1-based).</param>
/// <param name="PageSize">Page size.</param>
/// <param name="TotalCount">Total matching items.</param>
public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
