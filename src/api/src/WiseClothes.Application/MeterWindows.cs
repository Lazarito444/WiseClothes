namespace WiseClothes.Application;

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
