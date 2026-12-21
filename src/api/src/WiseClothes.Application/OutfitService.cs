using Microsoft.EntityFrameworkCore;
using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>
/// Outfits: manual builder and edits (free), metered generation, swaps, and
/// deletion. A generation counts once per outfit shown; editing a shown
/// outfit afterwards never counts again.
/// </summary>
public sealed class OutfitService
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;
    private readonly MeterService _meters;
    private readonly IOutfitGenerator _generator;
    private readonly WeatherService _weather;

    /// <summary>Creates the outfit service.</summary>
    /// <param name="db">Persistence port.</param>
    /// <param name="clock">Clock port.</param>
    /// <param name="meters">Meter service.</param>
    /// <param name="generator">Outfit generator port.</param>
    /// <param name="weather">Weather service.</param>
    public OutfitService(IAppDbContext db, IClock clock, MeterService meters, IOutfitGenerator generator, WeatherService weather)
    {
        _db = db;
        _clock = clock;
        _meters = meters;
        _generator = generator;
        _weather = weather;
    }

    /// <summary>Lists the user's outfits, newest first, paged.</summary>
    /// <param name="user">The owner.</param>
    /// <param name="page">1-based page.</param>
    /// <param name="pageSize">Page size.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The page.</returns>
    public async Task<PagedResponse<OutfitDto>> ListAsync(User user, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        (int normalizedPage, int normalizedSize) = Mapping.NormalizePaging(page, pageSize);
        IQueryable<Outfit> query = _db.Outfits
            .Include(o => o.Items).ThenInclude(i => i.ClosetItem!).ThenInclude(i => i.Images)
            .Where(o => o.UserId == user.Id && !o.IsDeleted);
        // Sort/page in memory: SQLite cannot ORDER BY DateTimeOffset, and
        // per-user outfit volumes are small at beta scale.
        List<Outfit> all = await query.ToListAsync(cancellationToken).ConfigureAwait(false);
        int total = all.Count;
        List<Outfit> outfits = all
            .OrderByDescending(o => o.CreatedAtUtc)
            .Skip((normalizedPage - 1) * normalizedSize)
            .Take(normalizedSize)
            .ToList();
        List<OutfitDto> dtos = outfits.Select(Mapping.ToDto).ToList();
        return new PagedResponse<OutfitDto>(dtos, normalizedPage, normalizedSize, total);
    }

    /// <summary>Loads one owned outfit with items and images.</summary>
    /// <param name="user">The owner.</param>
    /// <param name="outfitId">Outfit id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The outfit.</returns>
    public async Task<Outfit> GetOwnedAsync(User user, Guid outfitId, CancellationToken cancellationToken = default)
    {
        Outfit? outfit = await _db.Outfits
            .Include(o => o.Items).ThenInclude(i => i.ClosetItem!).ThenInclude(i => i.Images)
            .FirstOrDefaultAsync(o => o.Id == outfitId && o.UserId == user.Id && !o.IsDeleted, cancellationToken)
            .ConfigureAwait(false);
        if (outfit is null)
        {
            throw AppException.NotFound(ErrorCodes.NotFound, "Outfit not found.");
        }

        return outfit;
    }

    /// <summary>Creates a manual outfit from builder selections (free).</summary>
    /// <param name="user">The owner.</param>
    /// <param name="request">Selections and metadata.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created outfit.</returns>
    public async Task<OutfitDto> CreateManualAsync(User user, CreateOutfitRequest request, CancellationToken cancellationToken = default)
    {
        Outfit outfit = new Outfit
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Title = string.IsNullOrWhiteSpace(request.Title) ? null : request.Title.Trim(),
            Source = OutfitSource.Manual,
            Occasion = request.Occasion,
            Season = request.Season,
            CreatedAtUtc = _clock.UtcNow,
        };
        await AttachSelectionsAsync(user, outfit, request.Items, cancellationToken).ConfigureAwait(false);
        _db.Outfits.Add(outfit);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        Outfit saved = await GetOwnedAsync(user, outfit.Id, cancellationToken).ConfigureAwait(false);
        return Mapping.ToDto(saved);
    }

    /// <summary>
    /// Generates outfits (metered per outfit shown) using the planned date's
    /// weather snapshot when a city applies.
    /// </summary>
    /// <param name="user">The owner.</param>
    /// <param name="request">Occasion/date/city/count.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The generated outfits, weather used, and updated meters.</returns>
    public async Task<GenerateOutfitsResponse> GenerateAsync(User user, GenerateOutfitsRequest request, CancellationToken cancellationToken = default)
    {
        int count = Math.Clamp(request.Count, 1, 5);
        DateOnly date = request.Date ?? DateOnly.FromDateTime(_clock.UtcNow.UtcDateTime);
        string? cityId = !string.IsNullOrWhiteSpace(request.CityId) ? request.CityId : user.PreferredCityId;
        WeatherCity? city = string.IsNullOrWhiteSpace(cityId) ? null : WeatherCities.Find(cityId);
        if (!string.IsNullOrWhiteSpace(cityId) && city is null)
        {
            throw AppException.Validation(ErrorCodes.UnknownCity, "Unknown city.");
        }

        WeatherForecastResult? weather = city is null
            ? null
            : await _weather.GetForecastAsync(city.Id, date, cancellationToken).ConfigureAwait(false);

        await _meters.EnsureGenerationsAvailableAsync(user, count, cancellationToken).ConfigureAwait(false);

        List<ClosetItem> items = await _db.ClosetItems
            .Where(i => i.UserId == user.Id && !i.IsDeleted && !i.HasUnconfirmedTags)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        SeasonCode season = WeatherService.SeasonFor(weather?.TempMaxC, date, city);
        OutfitGenerationRequest generation = new OutfitGenerationRequest(
            request.Occasion,
            season,
            weather?.TempMaxC,
            weather?.ConditionCode,
            count);
        IReadOnlyList<GeneratedOutfitPlan> plans = await _generator
            .GenerateAsync(items, generation, Guid.NewGuid(), cancellationToken)
            .ConfigureAwait(false);
        if (plans.Count == 0)
        {
            throw AppException.Validation(
                ErrorCodes.ClosetIncomplete,
                "Your closet needs at least a top, a bottom (or a dress), and footwear to generate outfits.");
        }

        DateTimeOffset now = _clock.UtcNow;
        List<Outfit> outfits = new List<Outfit>();
        foreach (GeneratedOutfitPlan plan in plans)
        {
            Outfit outfit = new Outfit
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                Source = OutfitSource.AiGenerated,
                Occasion = request.Occasion,
                Season = season,
                WeatherCityId = weather?.CityId,
                WeatherDate = weather?.Date,
                WeatherTempMaxC = weather?.TempMaxC,
                WeatherCondition = weather?.ConditionCode,
                CreatedAtUtc = now,
            };
            int order = 0;
            foreach (OutfitItemSelection selection in plan.Selections)
            {
                outfit.Items.Add(new OutfitItem
                {
                    Id = Guid.NewGuid(),
                    ClosetItemId = selection.ClosetItemId,
                    Slot = selection.Slot,
                    SortOrder = order++,
                });
            }

            _db.Outfits.Add(outfit);
            outfits.Add(outfit);
            _db.GenerationUsageEvents.Add(new GenerationUsageEvent
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                OutfitId = outfit.Id,
                CountedAtUtc = now,
            });
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        List<OutfitDto> dtos = new List<OutfitDto>();
        foreach (Outfit outfit in outfits)
        {
            Outfit saved = await GetOwnedAsync(user, outfit.Id, cancellationToken).ConfigureAwait(false);
            dtos.Add(Mapping.ToDto(saved));
        }

        MeterSummary meters = await _meters.GetSummaryAsync(user, cancellationToken).ConfigureAwait(false);
        return new GenerateOutfitsResponse(dtos, weather, meters);
    }

    /// <summary>Swaps one outfit item for another owned item of the same slot (free).</summary>
    /// <param name="user">The owner.</param>
    /// <param name="outfitId">Outfit id.</param>
    /// <param name="request">Membership and replacement.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated outfit.</returns>
    public async Task<OutfitDto> SwapItemAsync(User user, Guid outfitId, SwapOutfitItemRequest request, CancellationToken cancellationToken = default)
    {
        Outfit outfit = await GetOwnedAsync(user, outfitId, cancellationToken).ConfigureAwait(false);
        OutfitItem? entry = outfit.Items.FirstOrDefault(i => i.Id == request.OutfitItemId);
        if (entry is null)
        {
            throw AppException.NotFound(ErrorCodes.NotFound, "Outfit item not found.");
        }

        ClosetItem replacement = await _db.ClosetItems
            .FirstOrDefaultAsync(i => i.Id == request.NewClosetItemId && i.UserId == user.Id && !i.IsDeleted, cancellationToken)
            .ConfigureAwait(false)
            ?? throw AppException.NotFound(ErrorCodes.NotFound, "Closet item not found.");
        if (replacement.Category != entry.Slot)
        {
            throw AppException.Validation(ErrorCodes.ValidationFailed, "Replacement must match the outfit slot category.");
        }

        entry.ClosetItemId = replacement.Id;
        entry.ClosetItem = replacement;
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Mapping.ToDto(outfit);
    }

    /// <summary>Adds an item to an outfit (free).</summary>
    /// <param name="user">The owner.</param>
    /// <param name="outfitId">Outfit id.</param>
    /// <param name="request">Item and slot.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated outfit.</returns>
    public async Task<OutfitDto> AddItemAsync(User user, Guid outfitId, AddOutfitItemRequest request, CancellationToken cancellationToken = default)
    {
        Outfit outfit = await GetOwnedAsync(user, outfitId, cancellationToken).ConfigureAwait(false);
        ClosetItem item = await _db.ClosetItems
            .FirstOrDefaultAsync(i => i.Id == request.ClosetItemId && i.UserId == user.Id && !i.IsDeleted, cancellationToken)
            .ConfigureAwait(false)
            ?? throw AppException.NotFound(ErrorCodes.NotFound, "Closet item not found.");
        if (outfit.Items.Any(i => i.ClosetItemId == item.Id))
        {
            throw AppException.Conflict(ErrorCodes.ValidationFailed, "Item is already in this outfit.");
        }

        outfit.Items.Add(new OutfitItem
        {
            Id = Guid.NewGuid(),
            ClosetItemId = item.Id,
            ClosetItem = item,
            Slot = request.Slot,
            SortOrder = outfit.Items.Count,
        });
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Mapping.ToDto(outfit);
    }

    /// <summary>Removes an item from an outfit (free).</summary>
    /// <param name="user">The owner.</param>
    /// <param name="outfitId">Outfit id.</param>
    /// <param name="outfitItemId">Membership id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated outfit.</returns>
    public async Task<OutfitDto> RemoveItemAsync(User user, Guid outfitId, Guid outfitItemId, CancellationToken cancellationToken = default)
    {
        Outfit outfit = await GetOwnedAsync(user, outfitId, cancellationToken).ConfigureAwait(false);
        OutfitItem? entry = outfit.Items.FirstOrDefault(i => i.Id == outfitItemId);
        if (entry is null)
        {
            throw AppException.NotFound(ErrorCodes.NotFound, "Outfit item not found.");
        }

        outfit.Items.Remove(entry);
        _db.OutfitItems.Remove(entry);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Mapping.ToDto(outfit);
    }

    /// <summary>Updates title/occasion/season (free).</summary>
    /// <param name="user">The owner.</param>
    /// <param name="outfitId">Outfit id.</param>
    /// <param name="title">New title (null keeps current).</param>
    /// <param name="occasion">New occasion.</param>
    /// <param name="season">New season.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated outfit.</returns>
    public async Task<OutfitDto> UpdateAsync(User user, Guid outfitId, string? title, OccasionCode? occasion, SeasonCode? season, CancellationToken cancellationToken = default)
    {
        Outfit outfit = await GetOwnedAsync(user, outfitId, cancellationToken).ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(title))
        {
            outfit.Title = title.Trim();
        }

        if (occasion.HasValue)
        {
            outfit.Occasion = occasion.Value;
        }

        if (season.HasValue)
        {
            outfit.Season = season.Value;
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Mapping.ToDto(outfit);
    }

    /// <summary>Soft-deletes an outfit.</summary>
    /// <param name="user">The owner.</param>
    /// <param name="outfitId">Outfit id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task DeleteAsync(User user, Guid outfitId, CancellationToken cancellationToken = default)
    {
        Outfit outfit = await GetOwnedAsync(user, outfitId, cancellationToken).ConfigureAwait(false);
        outfit.IsDeleted = true;
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task AttachSelectionsAsync(User user, Outfit outfit, IReadOnlyList<OutfitItemSelection> selections, CancellationToken cancellationToken)
    {
        if (selections is null || selections.Count == 0)
        {
            throw AppException.Validation(ErrorCodes.ValidationFailed, "An outfit needs at least one item.");
        }

        HashSet<Guid> seenItems = new HashSet<Guid>();
        HashSet<GarmentCategory> seenSlots = new HashSet<GarmentCategory>();
        int order = 0;
        foreach (OutfitItemSelection selection in selections)
        {
            if (!seenItems.Add(selection.ClosetItemId))
            {
                throw AppException.Validation(ErrorCodes.ValidationFailed, "An item can appear only once in an outfit.");
            }

            if (selection.Slot != GarmentCategory.Accessory && !seenSlots.Add(selection.Slot))
            {
                throw AppException.Validation(ErrorCodes.ValidationFailed, "Each core slot can hold only one item.");
            }

            ClosetItem item = await _db.ClosetItems
                .Include(i => i.Images)
                .FirstOrDefaultAsync(i => i.Id == selection.ClosetItemId && i.UserId == user.Id && !i.IsDeleted, cancellationToken)
                .ConfigureAwait(false)
                ?? throw AppException.NotFound(ErrorCodes.NotFound, "Closet item not found.");
            outfit.Items.Add(new OutfitItem
            {
                Id = Guid.NewGuid(),
                ClosetItemId = item.Id,
                ClosetItem = item,
                Slot = selection.Slot,
                SortOrder = order++,
            });
        }
    }
}
