namespace Finance.Api.Entities;

/// <summary>
/// Official rate: 1 unit of <see cref="FromCurrency"/> costs <see cref="Rate"/> units of <see cref="ToCurrency"/> on <see cref="Date"/>.
/// Rates are shared by all users. The NBU publishes them against UAH, which is used as the pivot for cross rates.
/// </summary>
public class ExchangeRate
{
    public DateOnly Date { get; set; }
    public required string FromCurrency { get; set; }
    public required string ToCurrency { get; set; }
    public decimal Rate { get; set; }
    public string Source { get; set; } = "manual";
}
