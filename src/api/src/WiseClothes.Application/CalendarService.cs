using Microsoft.EntityFrameworkCore;
using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>
/// In-app calendar of planned/worn outfits. This is the only calendar in
/// v1 (no external sync). Weather is snapshotted onto the entry when it is
/// written, using the user's picked city (never GPS).
/// </summary>
public sealed class CalendarService
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;
    private readonly WeatherService _weather;

    /// <summary>Creates the calendar service.</summary>
    /// <param name="db">Persistence port.</param>
    /// <param name="clock">Clock port.</param>
    /// <param name="weather">Weather service.</param>
    public CalendarService(IAppDbContext db, IClock clock, WeatherService weather)
    {
        _db = db;
        _clock = clock;
        _weather = weather;
    }

    /// <summary>Lists entries in a date range, ordered by date.</summary>
    /// <param name="user">The owner.</param>
    /// <param name="from">Range start (inclusive).</param>
    /// <param name="to">Range end (inclusive).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The entries.</returns>
    public async Task<IReadOnlyList<CalendarEntryDto>> ListRangeAsync(User user, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        if (to < from)
        {
            throw AppException.Validation(ErrorCodes.ValidationFailed, "Range end must not precede its start.");
        }

        List<CalendarEntry> loaded = await _db.CalendarEntries
            .Include(e => e.Outfit).ThenInclude(o => o!.Items).ThenInclude(i => i.ClosetItem).ThenInclude(i => i!.Images)
            .Where(e => e.UserId == user.Id && e.Date >= from && e.Date <= to)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        // Sort in memory: SQLite cannot ORDER BY DateTimeOffset.
        List<CalendarEntry> entries = loaded.OrderBy(e => e.Date).ThenBy(e => e.CreatedAtUtc).ToList();
        return entries.Select(Mapping.ToDto).ToList();
    }

    /// <summary>Creates an entry and snapshots its weather.</summary>
    /// <param name="user">The owner.</param>
    /// <param name="request">Entry data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created entry.</returns>
    public async Task<CalendarEntryDto> CreateAsync(User user, CreateCalendarEntryRequest request, CancellationToken cancellationToken = default)
    {
        Outfit outfit = await _db.Outfits
            .Include(o => o.Items).ThenInclude(i => i.ClosetItem!).ThenInclude(i => i.Images)
            .FirstOrDefaultAsync(o => o.Id == request.OutfitId && o.UserId == user.Id && !o.IsDeleted, cancellationToken)
            .ConfigureAwait(false)
            ?? throw AppException.NotFound(ErrorCodes.NotFound, "Outfit not found.");

        CalendarEntry entry = new CalendarEntry
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            OutfitId = outfit.Id,
            Outfit = outfit,
            Date = request.Date,
            Kind = request.Kind,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            CreatedAtUtc = _clock.UtcNow,
        };
        await SnapshotWeatherAsync(user, entry, request.CityId, cancellationToken).ConfigureAwait(false);
        _db.CalendarEntries.Add(entry);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Mapping.ToDto(entry);
    }

    /// <summary>Loads one owned entry with its outfit.</summary>
    /// <param name="user">The owner.</param>
    /// <param name="entryId">Entry id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The entry.</returns>
    public async Task<CalendarEntry> GetOwnedAsync(User user, Guid entryId, CancellationToken cancellationToken = default)
    {
        CalendarEntry? entry = await _db.CalendarEntries
            .Include(e => e.Outfit).ThenInclude(o => o!.Items).ThenInclude(i => i.ClosetItem).ThenInclude(i => i!.Images)
            .FirstOrDefaultAsync(e => e.Id == entryId && e.UserId == user.Id, cancellationToken)
            .ConfigureAwait(false);
        if (entry is null)
        {
            throw AppException.NotFound(ErrorCodes.NotFound, "Calendar entry not found.");
        }

        return entry;
    }

    /// <summary>Updates an entry; supplying a city re-snapshots weather.</summary>
    /// <param name="user">The owner.</param>
    /// <param name="entryId">Entry id.</param>
    /// <param name="request">Fields to change.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated entry.</returns>
    public async Task<CalendarEntryDto> UpdateAsync(User user, Guid entryId, UpdateCalendarEntryRequest request, CancellationToken cancellationToken = default)
    {
        CalendarEntry entry = await GetOwnedAsync(user, entryId, cancellationToken).ConfigureAwait(false);
        if (request.OutfitId.HasValue && request.OutfitId.Value != entry.OutfitId)
        {
            Outfit outfit = await _db.Outfits
                .Include(o => o.Items).ThenInclude(i => i.ClosetItem!).ThenInclude(i => i.Images)
                .FirstOrDefaultAsync(o => o.Id == request.OutfitId.Value && o.UserId == user.Id && !o.IsDeleted, cancellationToken)
                .ConfigureAwait(false)
                ?? throw AppException.NotFound(ErrorCodes.NotFound, "Outfit not found.");
            entry.OutfitId = outfit.Id;
            entry.Outfit = outfit;
        }

        if (request.Date.HasValue)
        {
            entry.Date = request.Date.Value;
        }

        if (request.Kind.HasValue)
        {
            entry.Kind = request.Kind.Value;
        }

        if (request.Notes is not null)
        {
            entry.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.CityId))
        {
            await SnapshotWeatherAsync(user, entry, request.CityId, cancellationToken).ConfigureAwait(false);
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Mapping.ToDto(entry);
    }

    /// <summary>Deletes an entry.</summary>
    /// <param name="user">The owner.</param>
    /// <param name="entryId">Entry id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task DeleteAsync(User user, Guid entryId, CancellationToken cancellationToken = default)
    {
        CalendarEntry entry = await GetOwnedAsync(user, entryId, cancellationToken).ConfigureAwait(false);
        _db.CalendarEntries.Remove(entry);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task SnapshotWeatherAsync(User user, CalendarEntry entry, string? cityId, CancellationToken cancellationToken)
    {
        string? effectiveCity = !string.IsNullOrWhiteSpace(cityId) ? cityId : user.PreferredCityId;
        WeatherForecastResult? forecast = await _weather.GetForecastOrNullAsync(effectiveCity, entry.Date, cancellationToken).ConfigureAwait(false);
        if (forecast is null)
        {
            if (!string.IsNullOrWhiteSpace(effectiveCity) && WeatherCities.Find(effectiveCity) is null)
            {
                throw AppException.Validation(ErrorCodes.UnknownCity, "Unknown city.");
            }

            return;
        }

        entry.WeatherCityId = forecast.CityId;
        entry.WeatherTempMaxC = forecast.TempMaxC;
        entry.WeatherCondition = forecast.ConditionCode;
        entry.WeatherSnapshotAtUtc = _clock.UtcNow;
    }
}
