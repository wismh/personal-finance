using Dapper;
using Finance.Api.Data;
using Finance.Api.Domain;
using Finance.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Api.Repositories;

public sealed class ExchangeRateRepository(AppDbContext db)
{
    /// <summary>Inserts rates or updates existing ones for the same pair and date. Safe to repeat.</summary>
    public async Task<int> UpsertAsync(IEnumerable<ExchangeRate> rates, CancellationToken ct)
    {
        const string sql = """
            INSERT INTO exchange_rates (date, from_currency, to_currency, rate, source)
            VALUES (@Date, @FromCurrency, @ToCurrency, @Rate, @Source)
            ON CONFLICT (from_currency, to_currency, date) DO UPDATE SET rate = EXCLUDED.rate, source = EXCLUDED.source
            """;
        var list = rates.ToList();
        if (list.Count == 0)
            return 0;
        return await db.Database.GetDbConnection().ExecuteAsync(new CommandDefinition(sql, list, cancellationToken: ct));
    }

    /// <summary>Dates in [from, to] for which no rate of <paramref name="currency"/> is stored.</summary>
    public async Task<IReadOnlyList<DateOnly>> MissingDatesAsync(string currency, DateOnly from, DateOnly to, CancellationToken ct)
    {
        var existing = await db.ExchangeRates.AsNoTracking()
            .Where(r => r.FromCurrency == currency && r.ToCurrency == CurrencyConverter.Pivot && r.Date >= from && r.Date <= to)
            .Select(r => r.Date)
            .ToListAsync(ct);
        var set = existing.ToHashSet();
        var missing = new List<DateOnly>();
        for (var d = from; d <= to; d = d.AddDays(1))
        {
            if (!set.Contains(d))
                missing.Add(d);
        }
        return missing;
    }

    /// <summary>For each currency: the latest rate on or before <paramref name="date"/> plus the earliest rate as a fallback.</summary>
    public async Task<CurrencyConverter> ConverterForAsync(DateOnly date, CancellationToken ct)
    {
        const string sql = """
            SELECT DISTINCT ON (from_currency) date, from_currency, to_currency, rate, source
            FROM exchange_rates
            WHERE to_currency = 'UAH' AND date <= @Date
            ORDER BY from_currency, date DESC
            """;
        const string fallbackSql = """
            SELECT DISTINCT ON (from_currency) date, from_currency, to_currency, rate, source
            FROM exchange_rates
            WHERE to_currency = 'UAH'
            ORDER BY from_currency, date
            """;
        var connection = db.Database.GetDbConnection();
        var latest = await connection.QueryAsync<RateRow>(new CommandDefinition(sql, new { Date = date }, cancellationToken: ct));
        var earliest = await connection.QueryAsync<RateRow>(new CommandDefinition(fallbackSql, cancellationToken: ct));
        return new CurrencyConverter(latest.Concat(earliest).Select(r => r.ToEntity()));
    }

    public async Task<IReadOnlyList<ExchangeRate>> LatestAsync(DateOnly date, CancellationToken ct)
    {
        const string sql = """
            SELECT DISTINCT ON (from_currency) date, from_currency, to_currency, rate, source
            FROM exchange_rates
            WHERE to_currency = 'UAH' AND date <= @Date
            ORDER BY from_currency, date DESC
            """;
        var rows = await db.Database.GetDbConnection().QueryAsync<RateRow>(new CommandDefinition(sql, new { Date = date }, cancellationToken: ct));
        return rows.Select(r => r.ToEntity()).ToList();
    }

    private sealed class RateRow
    {
        public DateOnly Date { get; set; }
        public string FromCurrency { get; set; } = "";
        public string ToCurrency { get; set; } = "";
        public decimal Rate { get; set; }
        public string Source { get; set; } = "";

        public ExchangeRate ToEntity() => new()
        {
            Date = Date,
            FromCurrency = FromCurrency.Trim(),
            ToCurrency = ToCurrency.Trim(),
            Rate = Rate,
            Source = Source,
        };
    }
}
