using Finance.Api.Entities;
using Finance.Api.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace Finance.IntegrationTests.Infrastructure;

/// <summary>
/// The exchange_rates table is shared by all users and tests, so every test uses this one fixed set of rates.
/// USD: 40 from 2026-01-01, 41 from 2026-03-01. EUR: 44 from 2026-01-01, 45 from 2026-03-01.
/// </summary>
public static class TestRates
{
    public static readonly ExchangeRate[] All =
    [
        new() { FromCurrency = "USD", ToCurrency = "UAH", Date = new DateOnly(2026, 1, 1), Rate = 40m, Source = "test" },
        new() { FromCurrency = "USD", ToCurrency = "UAH", Date = new DateOnly(2026, 3, 1), Rate = 41m, Source = "test" },
        new() { FromCurrency = "EUR", ToCurrency = "UAH", Date = new DateOnly(2026, 1, 1), Rate = 44m, Source = "test" },
        new() { FromCurrency = "EUR", ToCurrency = "UAH", Date = new DateOnly(2026, 3, 1), Rate = 45m, Source = "test" },
    ];

    public static async Task SeedAsync(ApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ExchangeRateRepository>().UpsertAsync(All, CancellationToken.None);
    }
}
