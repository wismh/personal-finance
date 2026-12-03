using Dapper;
using Finance.Api.Data;
using Finance.Api.DTOs;
using Finance.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Api.Repositories;

public sealed record PeriodTotalsRow(decimal Income, decimal Expense, int TransactionCount, bool MissingRates);

/// <summary>
/// Aggregate reports in raw SQL. EF query filters do not apply here, so every query filters by <c>user_id</c> itself
/// (covered by isolation tests). Amounts are converted to the base currency at each operation's date with
/// <c>convert_amount</c>; transfers are excluded from income and expense everywhere. <c>to</c> is inclusive.
/// </summary>
public sealed class AnalyticsRepository(AppDbContext db)
{
    // Every query starts from this: the user's non-transfer operations in the period (they always have a category),
    // with the amount converted to the base currency.
    private const string Operations = """
        FROM transactions t
        JOIN accounts a ON a.id = t.account_id AND a.user_id = t.user_id
        JOIN categories c ON c.id = t.category_id AND c.user_id = t.user_id
        CROSS JOIN LATERAL (SELECT convert_amount(t.amount, a.currency, @Base, t.date) AS amount) conv
        WHERE t.user_id = @UserId AND t.type <> 'Transfer' AND t.date BETWEEN @From AND @To
        """;

    public Task<PeriodTotalsRow> TotalsAsync(Guid userId, string baseCurrency, DateOnly from, DateOnly to, CancellationToken ct) =>
        Connection.QuerySingleAsync<PeriodTotalsRow>(Command($"""
            SELECT COALESCE(SUM(conv.amount) FILTER (WHERE t.type = 'Income'), 0) AS income,
                   COALESCE(SUM(conv.amount) FILTER (WHERE t.type = 'Expense'), 0) AS expense,
                   COUNT(*)::int AS transactioncount,
                   COALESCE(BOOL_OR(conv.amount IS NULL), FALSE) AS missingrates
            {Operations}
            """, userId, baseCurrency, from, to, ct));

    /// <summary>Totals per category of one type, largest first, with each category's share of the total.</summary>
    public async Task<IReadOnlyList<CategoryBreakdownDto>> CategoriesAsync(
        Guid userId, string baseCurrency, DateOnly from, DateOnly to, TransactionType type, CancellationToken ct)
    {
        var rows = await Connection.QueryAsync<CategoryBreakdownDto>(Command($"""
            SELECT c.id AS categoryid, c.name, c.icon, c.color,
                   COALESCE(SUM(conv.amount), 0) AS amount,
                   COALESCE(ROUND(100 * SUM(conv.amount) / NULLIF(SUM(SUM(conv.amount)) OVER (), 0), 1), 0) AS percent,
                   COUNT(*)::int AS count
            {Operations} AND t.type = @Type
            GROUP BY c.id
            ORDER BY amount DESC, c.name
            """, userId, baseCurrency, from, to, ct, new { Type = type.ToString() }));
        return rows.ToList();
    }

    /// <summary>Income and expense per day or month, with empty periods filled with zeros.</summary>
    public async Task<IReadOnlyList<TimeseriesPointDto>> TimeseriesAsync(
        Guid userId, string baseCurrency, DateOnly from, DateOnly to, Granularity granularity, CancellationToken ct)
    {
        var unit = granularity == Granularity.Month ? "month" : "day";
        var rows = await Connection.QueryAsync<TimeseriesPointDto>(Command($"""
            WITH periods AS (
                SELECT p::date AS period
                FROM generate_series(date_trunc('{unit}', @From::date), @To::date, interval '1 {unit}') p
            ), totals AS (
                SELECT date_trunc('{unit}', t.date)::date AS period,
                       SUM(conv.amount) FILTER (WHERE t.type = 'Income') AS income,
                       SUM(conv.amount) FILTER (WHERE t.type = 'Expense') AS expense
                {Operations}
                GROUP BY 1
            )
            SELECT p.period, COALESCE(x.income, 0) AS income, COALESCE(x.expense, 0) AS expense
            FROM periods p
            LEFT JOIN totals x ON x.period = p.period
            ORDER BY p.period
            """, userId, baseCurrency, from, to, ct));
        return rows.ToList();
    }

    /// <summary>The largest expenses of the period, compared in the base currency.</summary>
    public async Task<IReadOnlyList<TopExpenseDto>> TopExpensesAsync(
        Guid userId, string baseCurrency, DateOnly from, DateOnly to, int limit, CancellationToken ct)
    {
        var rows = await Connection.QueryAsync<TopExpenseDto>(Command($"""
            SELECT t.id, t.date, t.amount, a.currency, conv.amount AS amountinbase,
                   c.name AS categoryname, c.icon AS categoryicon, a.name AS accountname, t.description
            {Operations} AND t.type = 'Expense'
            ORDER BY conv.amount DESC NULLS LAST, t.date DESC
            LIMIT @Limit
            """, userId, baseCurrency, from, to, ct, new { Limit = limit }));
        return rows.ToList();
    }

    private System.Data.Common.DbConnection Connection => db.Database.GetDbConnection();

    private static CommandDefinition Command(string sql, Guid userId, string baseCurrency, DateOnly from, DateOnly to, CancellationToken ct, object? extra = null)
    {
        var parameters = new DynamicParameters(new { UserId = userId, Base = baseCurrency, From = from, To = to });
        if (extra is not null)
            parameters.AddDynamicParams(extra);
        return new CommandDefinition(sql, parameters, cancellationToken: ct);
    }
}
