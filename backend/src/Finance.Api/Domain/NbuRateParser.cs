using System.Globalization;
using System.Text.Json;
using Finance.Api.Entities;

namespace Finance.Api.Domain;

/// <summary>Parses the NBU "statdirectory/exchange" JSON: [{"cc":"USD","rate":41.5,"exchangedate":"03.12.2026"}, ...].</summary>
public static class NbuRateParser
{
    public static IReadOnlyList<ExchangeRate> Parse(string json, IReadOnlyCollection<string> currencies)
    {
        using var doc = JsonDocument.Parse(json);
        var result = new List<ExchangeRate>();
        foreach (var item in doc.RootElement.EnumerateArray())
        {
            if (!item.TryGetProperty("cc", out var cc) || !item.TryGetProperty("rate", out var rate)
                || !item.TryGetProperty("exchangedate", out var date))
                continue;

            var code = cc.GetString();
            if (code is null || !currencies.Contains(code) || rate.ValueKind != JsonValueKind.Number || !rate.TryGetDecimal(out var value) || value <= 0)
                continue;
            if (!DateOnly.TryParseExact(date.GetString(), "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
                continue;

            result.Add(new ExchangeRate
            {
                Date = day,
                FromCurrency = code,
                ToCurrency = CurrencyConverter.Pivot,
                Rate = Math.Round(value, 8),
                Source = "nbu",
            });
        }

        return result;
    }
}
