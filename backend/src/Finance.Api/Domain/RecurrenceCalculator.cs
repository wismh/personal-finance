using Finance.Api.Entities;

namespace Finance.Api.Domain;

public sealed record DueOccurrences(IReadOnlyList<DateOnly> Dates, DateOnly NextRunDate);

/// <summary>Pure schedule maths for recurring templates.</summary>
public static class RecurrenceCalculator
{
    /// <summary>Safety cap: a template is never caught up by more than this many occurrences in one run.</summary>
    public const int MaxCatchUp = 520;

    /// <summary>
    /// The <paramref name="index"/>-th occurrence (0 = start). Monthly occurrences keep the start's day of month,
    /// clamped to the month length: 31 Jan → 28/29 Feb → 31 Mar.
    /// </summary>
    public static DateOnly Occurrence(DateOnly start, RecurrenceFrequency frequency, int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        if (frequency == RecurrenceFrequency.Weekly)
            return start.AddDays(7 * index);

        var firstOfMonth = new DateOnly(start.Year, start.Month, 1).AddMonths(index);
        var day = Math.Min(start.Day, DateTime.DaysInMonth(firstOfMonth.Year, firstOfMonth.Month));
        return new DateOnly(firstOfMonth.Year, firstOfMonth.Month, day);
    }

    /// <summary>The first occurrence strictly after <paramref name="after"/>.</summary>
    public static DateOnly NextAfter(DateOnly start, RecurrenceFrequency frequency, DateOnly after)
    {
        if (after < start)
            return start;
        var index = frequency == RecurrenceFrequency.Weekly
            ? (after.DayNumber - start.DayNumber) / 7
            : (after.Year - start.Year) * 12 + after.Month - start.Month;
        // The estimate is at most one step behind; move forward until strictly after.
        var candidate = Occurrence(start, frequency, index);
        while (candidate <= after)
            candidate = Occurrence(start, frequency, ++index);
        return candidate;
    }

    /// <summary>The first occurrence on or after <paramref name="date"/>.</summary>
    public static DateOnly FirstOnOrAfter(DateOnly start, RecurrenceFrequency frequency, DateOnly date) =>
        date <= start ? start : NextAfter(start, frequency, date.AddDays(-1));

    /// <summary>
    /// Every occurrence from <paramref name="nextRunDate"/> up to and including <paramref name="today"/> (missed runs included),
    /// and the next run date after them.
    /// </summary>
    public static DueOccurrences Due(DateOnly start, RecurrenceFrequency frequency, DateOnly nextRunDate, DateOnly today)
    {
        var dates = new List<DateOnly>();
        var next = nextRunDate;
        while (next <= today && dates.Count < MaxCatchUp)
        {
            dates.Add(next);
            next = NextAfter(start, frequency, next);
        }
        return new DueOccurrences(dates, next);
    }
}
