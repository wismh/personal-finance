using Dapper;
using Finance.Api.Auth;
using Finance.Api.Data;
using Finance.Api.Domain;
using Finance.Api.DTOs;
using Finance.Api.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Finance.Api.Services;

public sealed class DashboardService(
    AppDbContext db,
    AccountBalanceRepository balances,
    ExchangeRateRepository rates,
    UserContextService userContext,
    ICurrentUser currentUser)
{
    public async Task<DashboardDto> GetAsync(string? month, CancellationToken ct)
    {
        var (year, m) = await userContext.ResolveMonthAsync(month, ct);
        var (from, to) = BudgetProgress.MonthRange(year, m);
        var settings = await userContext.SettingsAsync(ct);
        var today = await userContext.TodayAsync(ct);
        var accountDtos = await AccountsInBaseAsync(settings.BaseCurrency, today, ct);

        var totals = await MonthTotalsAsync(settings.BaseCurrency, from, to, ct);
        return new DashboardDto(
            $"{year:D4}-{m:D2}",
            settings.BaseCurrency,
            accountDtos.Sum(a => a.BalanceInBase ?? 0m),
            today,
            accountDtos.Any(a => a.BalanceInBase is null) || totals.MissingRates,
            totals.Income,
            totals.Expense,
            totals.Income - totals.Expense,
            accountDtos);
    }

    /// <summary>Every account's balance in its own currency and converted to the base currency at today's rate.</summary>
    public async Task<IReadOnlyList<DashboardAccountDto>> AccountsInBaseAsync(string baseCurrency, DateOnly today, CancellationToken ct)
    {
        var accounts = await db.Accounts.AsNoTracking().OrderBy(a => a.CreatedAt).ToListAsync(ct);
        var balanceRows = await balances.GetAllAsync(currentUser.UserId, ct);
        var converter = await rates.ConverterForAsync(today, ct);
        return accounts.Select(a =>
        {
            var balance = balanceRows.TryGetValue(a.Id, out var row) ? row.Balance : a.InitialBalance;
            return new DashboardAccountDto(a.Id, a.Name, a.Currency, balance, converter.Convert(balance, a.Currency, baseCurrency, today), a.IsArchived);
        }).ToList();
    }

    private async Task<(decimal Income, decimal Expense, bool MissingRates)> MonthTotalsAsync(string baseCurrency, DateOnly from, DateOnly to, CancellationToken ct)
    {
        // Transfers move money between the user's own accounts, so they are neither income nor expense.
        const string sql = """
            SELECT COALESCE(SUM(c.converted) FILTER (WHERE t.type = 'Income'), 0) AS income,
                   COALESCE(SUM(c.converted) FILTER (WHERE t.type = 'Expense'), 0) AS expense,
                   COALESCE(BOOL_OR(c.converted IS NULL), FALSE) AS missingrates
            FROM transactions t
            JOIN accounts a ON a.id = t.account_id AND a.user_id = t.user_id
            CROSS JOIN LATERAL (SELECT convert_amount(t.amount, a.currency, @Base, t.date) AS converted) c
            WHERE t.user_id = @UserId AND t.type <> 'Transfer' AND t.date >= @From AND t.date < @To
            """;
        var row = await db.Database.GetDbConnection().QuerySingleAsync<(decimal Income, decimal Expense, bool MissingRates)>(
            new CommandDefinition(sql, new { UserId = currentUser.UserId, Base = baseCurrency, From = from, To = to }, cancellationToken: ct));
        return row;
    }
}
