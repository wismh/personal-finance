namespace Finance.Api.DTOs;

public enum Granularity
{
    Day,
    Month,
}

/// <summary>Period filter shared by the analytics endpoints. Without dates the current month is used.</summary>
public sealed class AnalyticsQuery
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
}

public sealed record AnalyticsSummaryDto(
    DateOnly From,
    DateOnly To,
    string BaseCurrency,
    decimal Income,
    decimal Expense,
    decimal Net,
    decimal TotalBalance,
    int TransactionCount,
    bool MissingRates);

public sealed record CategoryBreakdownDto(
    Guid CategoryId, string Name, string Icon, string Color, decimal Amount, decimal Percent, int Count);

public sealed record TimeseriesPointDto(DateOnly Period, decimal Income, decimal Expense);

public sealed record TimeseriesDto(Granularity Granularity, string BaseCurrency, IReadOnlyList<TimeseriesPointDto> Points);

public sealed record TopExpenseDto(
    Guid Id,
    DateOnly Date,
    decimal Amount,
    string Currency,
    decimal? AmountInBase,
    string CategoryName,
    string CategoryIcon,
    string AccountName,
    string? Description);
