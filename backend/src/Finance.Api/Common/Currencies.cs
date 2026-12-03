namespace Finance.Api.Common;

public static class Currencies
{
    /// <summary>Currencies offered in the UI. Base currency is limited to the plan's UAH/USD/EUR.</summary>
    public static readonly string[] Supported = ["UAH", "USD", "EUR"];

    /// <summary>Currencies an account may hold (ISO 4217 codes with NBU rates).</summary>
    public static readonly string[] AccountCurrencies = ["UAH", "USD", "EUR", "PLN", "GBP", "CHF"];

    public static bool IsSupported(string code) => Supported.Contains(code);

    public static bool IsAccountCurrency(string code) => AccountCurrencies.Contains(code);
}
