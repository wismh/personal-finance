using Dapper;
using Finance.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Finance.Api.Repositories;

public sealed record BudgetSpendingRow(Guid Id, Guid CategoryId, string CategoryName, string CategoryIcon, string CategoryColor, decimal Limit, decimal Spent);

public sealed class BudgetRepository(AppDbContext db)
{
    /// <summary>
    /// Open budgets with expenses of the month converted to the base currency at each operation's date.
    /// Transfers are excluded by type. Filtered by user_id explicitly (raw SQL bypasses EF query filters).
    /// </summary>
    public async Task<IReadOnlyList<BudgetSpendingRow>> GetWithSpendingAsync(Guid userId, string baseCurrency, DateOnly from, DateOnly toExclusive, CancellationToken ct)
    {
        const string sql = """
            SELECT b.id, b.category_id AS categoryid, c.name AS categoryname, c.icon AS categoryicon, c.color AS categorycolor,
                   b.amount AS "limit",
                   COALESCE(SUM(convert_amount(t.amount, a.currency, @Base, t.date)), 0) AS spent
            FROM budgets b
            JOIN categories c ON c.id = b.category_id AND c.user_id = b.user_id
            LEFT JOIN transactions t
                   ON t.user_id = b.user_id AND t.category_id = b.category_id AND t.type = 'Expense'
                  AND t.date >= @From AND t.date < @To
            LEFT JOIN accounts a ON a.id = t.account_id AND a.user_id = t.user_id
            WHERE b.user_id = @UserId AND b.closed_at IS NULL
            GROUP BY b.id, c.id
            ORDER BY c.name
            """;
        var rows = await db.Database.GetDbConnection().QueryAsync<BudgetSpendingRow>(new CommandDefinition(sql,
            new { UserId = userId, Base = baseCurrency, From = from, To = toExclusive }, cancellationToken: ct));
        return rows.ToList();
    }
}
