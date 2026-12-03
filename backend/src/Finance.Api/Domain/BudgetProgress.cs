using System.Globalization;

namespace Finance.Api.Domain;

public enum BudgetStatus
{
    Ok,
    /// <summary>80% of the limit or more.</summary>
    Warning,
    /// <summary>More than 100% of the limit.</summary>
    Exceeded,
}

public sealed record BudgetProgressResult(decimal Percent, decimal Remaining, BudgetStatus Status);

public static class BudgetProgress
{
    public const decimal WarningThreshold = 80m;
    public const decimal ExceededThreshold = 100m;

    public static BudgetProgressResult Calculate(decimal limit, decimal spent)
    {
        if (limit <= 0)
            throw new ArgumentOutOfRangeException(nameof(limit), "Limit must be positive.");

        var percent = Math.Round(spent / limit * 100m, 1, MidpointRounding.AwayFromZero);
        // Status uses the exact ratio, not the rounded percent: 12 000.01 of 12 000 is over the limit.
        var ratio = spent / limit * 100m;
        var status = ratio > ExceededThreshold ? BudgetStatus.Exceeded
            : ratio >= WarningThreshold ? BudgetStatus.Warning
            : BudgetStatus.Ok;
        return new BudgetProgressResult(percent, limit - spent, status);
    }

    /// <summary>Month boundaries as calendar dates: [first day, first day of next month). No time zones involved.</summary>
    public static (DateOnly From, DateOnly ToExclusive) MonthRange(int year, int month)
    {
        var from = new DateOnly(year, month, 1);
        return (from, from.AddMonths(1));
    }

    /// <summary>Parses "YYYY-MM"; returns false for anything else.</summary>
    public static bool TryParseMonth(string? value, out (int Year, int Month) month)
    {
        month = default;
        if (!DateOnly.TryParseExact(value + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return false;
        month = (date.Year, date.Month);
        return true;
    }
}
