using Finance.Api.Auth;
using Finance.Api.Common;
using Finance.Api.Domain;
using Finance.Api.DTOs;
using Finance.Api.Entities;
using Finance.Api.Repositories;

namespace Finance.Api.Services;

public sealed class AnalyticsService(
    AnalyticsRepository analytics,
    DashboardService dashboard,
    UserContextService userContext,
    ICurrentUser currentUser)
{
    /// <summary>Longest period a report may cover; daily series are limited further.</summary>
    public const int MaxPeriodDays = 3660;
    public const int MaxDailyPoints = 366;

    public async Task<AnalyticsSummaryDto> SummaryAsync(AnalyticsQuery query, CancellationToken ct)
    {
        var (from, to) = await PeriodAsync(query, ct);
        var settings = await userContext.SettingsAsync(ct);
        var totals = await analytics.TotalsAsync(currentUser.UserId, settings.BaseCurrency, from, to, ct);
        var accounts = await dashboard.AccountsInBaseAsync(settings.BaseCurrency, await userContext.TodayAsync(ct), ct);
        return new AnalyticsSummaryDto(from, to, settings.BaseCurrency, totals.Income, totals.Expense, totals.Income - totals.Expense,
            accounts.Sum(a => a.BalanceInBase ?? 0m), totals.TransactionCount, totals.MissingRates || accounts.Any(a => a.BalanceInBase is null));
    }

    public async Task<IReadOnlyList<CategoryBreakdownDto>> CategoriesAsync(AnalyticsQuery query, TransactionType type, CancellationToken ct)
    {
        if (type == TransactionType.Transfer)
            throw new BusinessValidationException("type", "Перекази не входять в аналітику доходів і витрат");
        var (from, to) = await PeriodAsync(query, ct);
        return await analytics.CategoriesAsync(currentUser.UserId, (await userContext.SettingsAsync(ct)).BaseCurrency, from, to, type, ct);
    }

    public async Task<TimeseriesDto> TimeseriesAsync(AnalyticsQuery query, Granularity granularity, CancellationToken ct)
    {
        var (from, to) = await PeriodAsync(query, ct);
        if (granularity == Granularity.Day && to.DayNumber - from.DayNumber + 1 > MaxDailyPoints)
            throw new BusinessValidationException("granularity", "Для періоду понад рік оберіть групування по місяцях");
        var baseCurrency = (await userContext.SettingsAsync(ct)).BaseCurrency;
        var points = await analytics.TimeseriesAsync(currentUser.UserId, baseCurrency, from, to, granularity, ct);
        return new TimeseriesDto(granularity, baseCurrency, points);
    }

    public async Task<IReadOnlyList<TopExpenseDto>> TopExpensesAsync(AnalyticsQuery query, int limit, CancellationToken ct)
    {
        var (from, to) = await PeriodAsync(query, ct);
        return await analytics.TopExpensesAsync(currentUser.UserId, (await userContext.SettingsAsync(ct)).BaseCurrency, from, to, Math.Clamp(limit, 1, 20), ct);
    }

    /// <summary>The requested period, or the current month in the user's time zone. Both ends are inclusive.</summary>
    private async Task<(DateOnly From, DateOnly To)> PeriodAsync(AnalyticsQuery query, CancellationToken ct)
    {
        if (query.From is null || query.To is null)
        {
            var today = await userContext.TodayAsync(ct);
            var (start, endExclusive) = BudgetProgress.MonthRange(today.Year, today.Month);
            return (query.From ?? start, query.To ?? endExclusive.AddDays(-1));
        }
        if (query.From > query.To)
            throw new BusinessValidationException("from", "Початок періоду пізніше за кінець");
        if (query.To.Value.DayNumber - query.From.Value.DayNumber > MaxPeriodDays)
            throw new BusinessValidationException("to", "Період не може бути довшим за 10 років");
        return (query.From.Value, query.To.Value);
    }
}
