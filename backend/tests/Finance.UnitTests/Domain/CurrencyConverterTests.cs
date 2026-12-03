using Finance.Api.Domain;
using Finance.Api.Entities;

namespace Finance.UnitTests.Domain;

public sealed class CurrencyConverterTests
{
    private static ExchangeRate Rate(string currency, int month, int day, decimal rate) => new()
    {
        FromCurrency = currency,
        ToCurrency = "UAH",
        Date = new DateOnly(2026, month, day),
        Rate = rate,
    };

    private static readonly CurrencyConverter Converter = new([
        Rate("USD", 3, 1, 40m),
        Rate("USD", 3, 10, 41m),
        Rate("USD", 3, 20, 42m),
        Rate("EUR", 3, 1, 44m),
    ]);

    [Fact]
    public void Uses_the_rate_of_the_exact_date()
    {
        Assert.Equal(4100m, Converter.Convert(100m, "USD", "UAH", new DateOnly(2026, 3, 10)));
    }

    [Fact]
    public void Uses_the_closest_previous_rate_when_the_date_has_none()
    {
        Assert.Equal(4100m, Converter.Convert(100m, "USD", "UAH", new DateOnly(2026, 3, 19)));
        Assert.Equal(4200m, Converter.Convert(100m, "USD", "UAH", new DateOnly(2026, 12, 31)));
    }

    [Fact]
    public void Falls_back_to_the_earliest_rate_for_dates_before_any_rate()
    {
        Assert.Equal(4000m, Converter.Convert(100m, "USD", "UAH", new DateOnly(2025, 1, 1)));
    }

    [Fact]
    public void Converts_from_base_currency_and_between_two_foreign_currencies_via_UAH()
    {
        var day = new DateOnly(2026, 3, 1);
        Assert.Equal(25m, Converter.Convert(1000m, "UAH", "USD", day));
        // 100 EUR = 4400 UAH = 110 USD at 40 UAH/USD.
        Assert.Equal(110m, Converter.Convert(100m, "EUR", "USD", day));
    }

    [Fact]
    public void Rounds_to_two_decimals_half_away_from_zero()
    {
        var converter = new CurrencyConverter([Rate("USD", 1, 1, 41.1234m)]);
        var day = new DateOnly(2026, 1, 1);

        Assert.Equal(41.12m, converter.Convert(1m, "USD", "UAH", day));
        Assert.Equal(0.01m, converter.Convert(0.5m, "UAH", "USD", day)); // 0.012158
        Assert.Equal(0.13m, new CurrencyConverter([Rate("USD", 1, 1, 0.25m)]).Convert(0.5m, "USD", "UAH", day)); // 0.125 -> 0.13
    }

    [Fact]
    public void Same_currency_is_returned_unchanged_and_unknown_currency_gives_null()
    {
        Assert.Equal(12.345m, Converter.Convert(12.345m, "PLN", "PLN", new DateOnly(2026, 3, 1)));
        Assert.Null(Converter.Convert(10m, "GBP", "UAH", new DateOnly(2026, 3, 1)));
    }
}
