using Finance.Api.Entities;

namespace Finance.Api.Domain;

/// <summary>
/// Converts amounts between currencies using rates against a pivot currency (UAH, as published by the NBU).
/// For a date it takes the latest rate on or before that date; if there is none yet, the earliest later one.
/// Results are rounded to 2 decimals, half away from zero, the same as PostgreSQL's round(numeric).
/// The SQL function <c>convert_amount</c> implements the same rules for aggregate queries.
/// </summary>
public sealed class CurrencyConverter
{
    public const string Pivot = "UAH";

    private readonly Dictionary<string, (DateOnly Date, decimal Rate)[]> _rates;

    public CurrencyConverter(IEnumerable<ExchangeRate> rates)
    {
        _rates = rates
            .Where(r => r.ToCurrency == Pivot)
            .GroupBy(r => r.FromCurrency)
            .ToDictionary(g => g.Key, g => g.Select(r => (r.Date, r.Rate)).OrderBy(r => r.Date).ToArray());
    }

    /// <summary>Price of one unit of <paramref name="currency"/> in UAH on <paramref name="date"/>, or null if unknown.</summary>
    public decimal? PivotRate(string currency, DateOnly date)
    {
        if (currency == Pivot)
            return 1m;
        if (!_rates.TryGetValue(currency, out var series) || series.Length == 0)
            return null;

        // Binary search for the last rate on or before the date.
        int lo = 0, hi = series.Length - 1, found = -1;
        while (lo <= hi)
        {
            var mid = (lo + hi) / 2;
            if (series[mid].Date <= date)
            {
                found = mid;
                lo = mid + 1;
            }
            else
            {
                hi = mid - 1;
            }
        }

        return found >= 0 ? series[found].Rate : series[0].Rate;
    }

    public decimal? Rate(string from, string to, DateOnly date)
    {
        if (from == to)
            return 1m;
        var fromRate = PivotRate(from, date);
        var toRate = PivotRate(to, date);
        return fromRate is null || toRate is null ? null : fromRate / toRate;
    }

    public decimal? Convert(decimal amount, string from, string to, DateOnly date)
    {
        if (from == to)
            return amount;
        var fromRate = PivotRate(from, date);
        var toRate = PivotRate(to, date);
        if (fromRate is null || toRate is null)
            return null;
        return Math.Round(amount * fromRate.Value / toRate.Value, 2, MidpointRounding.AwayFromZero);
    }
}
