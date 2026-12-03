using Dapper;
using Finance.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Finance.Api.Repositories;

public sealed record AccountBalanceRow(Guid Id, decimal Balance, bool HasTransactions);

/// <summary>
/// Balances are never stored: initial balance + income − expenses − transfers out + transfers in.
/// Raw SQL is not covered by EF query filters, so every query filters by user_id explicitly.
/// </summary>
public sealed class AccountBalanceRepository(AppDbContext db)
{
    private const string Sql = """
        SELECT a.id,
               a.initial_balance
                 + COALESCE(o.total, 0)
                 + COALESCE(i.total, 0) AS balance,
               (o.cnt IS NOT NULL OR i.cnt IS NOT NULL) AS hastransactions
        FROM accounts a
        LEFT JOIN LATERAL (
            SELECT SUM(CASE WHEN t.type = 'Income' THEN t.amount ELSE -t.amount END) AS total, COUNT(*) AS cnt
            FROM transactions t
            WHERE t.account_id = a.id AND t.user_id = @UserId
            HAVING COUNT(*) > 0
        ) o ON TRUE
        LEFT JOIN LATERAL (
            SELECT SUM(t.to_amount) AS total, COUNT(*) AS cnt
            FROM transactions t
            WHERE t.to_account_id = a.id AND t.user_id = @UserId
            HAVING COUNT(*) > 0
        ) i ON TRUE
        WHERE a.user_id = @UserId
        """;

    public async Task<Dictionary<Guid, AccountBalanceRow>> GetAllAsync(Guid userId, CancellationToken ct)
    {
        var rows = await db.Database.GetDbConnection()
            .QueryAsync<AccountBalanceRow>(new CommandDefinition(Sql, new { UserId = userId }, cancellationToken: ct));
        return rows.ToDictionary(r => r.Id);
    }

    public async Task<decimal> GetBalanceAsync(Guid userId, Guid accountId, CancellationToken ct)
    {
        var row = await db.Database.GetDbConnection().QuerySingleOrDefaultAsync<AccountBalanceRow>(
            new CommandDefinition(Sql + " AND a.id = @AccountId", new { UserId = userId, AccountId = accountId }, cancellationToken: ct));
        return row?.Balance ?? 0m;
    }
}
