using Finance.Api.Domain;

namespace Finance.UnitTests.Domain;

public sealed class NbuRateParserTests
{
    [Fact]
    public void Parses_requested_currencies_and_skips_the_rest()
    {
        const string json = """
            [
              {"r030":840,"txt":"Долар США","rate":41.4567,"cc":"USD","exchangedate":"03.12.2026"},
              {"r030":978,"txt":"Євро","rate":45.1,"cc":"EUR","exchangedate":"03.12.2026"},
              {"r030":392,"txt":"Єна","rate":0.27,"cc":"JPY","exchangedate":"03.12.2026"},
              {"r030":985,"txt":"Злотий","rate":"bad","cc":"PLN","exchangedate":"03.12.2026"}
            ]
            """;

        var rates = NbuRateParser.Parse(json, ["USD", "EUR", "PLN"]);

        Assert.Equal(2, rates.Count);
        var usd = rates.Single(r => r.FromCurrency == "USD");
        Assert.Equal(41.4567m, usd.Rate);
        Assert.Equal("UAH", usd.ToCurrency);
        Assert.Equal(new DateOnly(2026, 12, 3), usd.Date);
        Assert.Equal("nbu", usd.Source);
    }
}
