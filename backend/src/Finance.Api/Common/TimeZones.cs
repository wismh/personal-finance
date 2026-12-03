namespace Finance.Api.Common;

public static class TimeZones
{
    // Older tz databases (e.g. Windows ICU) only know the pre-2022 spelling, newer ones only the new one.
    private static readonly Dictionary<string, string> Aliases = new()
    {
        ["Europe/Kyiv"] = "Europe/Kiev",
        ["Europe/Kiev"] = "Europe/Kyiv",
    };

    public static bool IsValid(string id) => TryFind(id, out _);

    public static TimeZoneInfo FindOrUtc(string id) => TryFind(id, out var tz) ? tz : TimeZoneInfo.Utc;

    /// <summary>Today's calendar date in the given time zone.</summary>
    public static DateOnly Today(TimeProvider time, string timeZoneId) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time.GetUtcNow(), FindOrUtc(timeZoneId)).DateTime);

    private static bool TryFind(string id, out TimeZoneInfo tz)
    {
        if (TimeZoneInfo.TryFindSystemTimeZoneById(id, out var found)
            || (Aliases.TryGetValue(id, out var alias) && TimeZoneInfo.TryFindSystemTimeZoneById(alias, out found)))
        {
            tz = found;
            return true;
        }

        tz = TimeZoneInfo.Utc;
        return false;
    }
}
