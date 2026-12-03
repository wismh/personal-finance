using Finance.Api.Common;
using Finance.Api.Domain;
using Finance.Api.Entities;

namespace Finance.Api.BackgroundJobs;

/// <summary>Downloads official rates from the National Bank of Ukraine public API.</summary>
public sealed class NbuRateClient(HttpClient http)
{
    public static readonly string[] Currencies = Finance.Api.Common.Currencies.AccountCurrencies.Where(c => c != CurrencyConverter.Pivot).ToArray();

    public async Task<IReadOnlyList<ExchangeRate>> GetRatesAsync(DateOnly date, CancellationToken ct)
    {
        var json = await http.GetStringAsync($"NBUStatService/v1/statdirectory/exchange?date={date:yyyyMMdd}&json", ct);
        return NbuRateParser.Parse(json, Currencies);
    }
}
