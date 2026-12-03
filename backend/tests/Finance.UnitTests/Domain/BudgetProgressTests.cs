using Finance.Api.Domain;

namespace Finance.UnitTests.Domain;

public sealed class BudgetProgressTests
{
    [Theory]
    [InlineData(0, 0, BudgetStatus.Ok)]
    [InlineData(7_999.99, 66.7, BudgetStatus.Ok)]
    [InlineData(9_600, 80.0, BudgetStatus.Warning)]
    [InlineData(9_595, 80.0, BudgetStatus.Ok)]
    [InlineData(12_000, 100.0, BudgetStatus.Warning)]
    [InlineData(12_000.01, 100.0, BudgetStatus.Exceeded)]
    [InlineData(12_013, 100.1, BudgetStatus.Exceeded)]
    [InlineData(18_000, 150.0, BudgetStatus.Exceeded)]
    public void Status_follows_80_and_100_percent_thresholds(decimal spent, decimal percent, BudgetStatus status)
    {
        var result = BudgetProgress.Calculate(12_000m, spent);

        Assert.Equal(percent, result.Percent);
        Assert.Equal(status, result.Status);
        Assert.Equal(12_000m - spent, result.Remaining);
    }

    [Fact]
    public void Warning_starts_exactly_at_80_percent()
    {
        Assert.Equal(BudgetStatus.Ok, BudgetProgress.Calculate(1000m, 799.4m).Status);
        Assert.Equal(BudgetStatus.Warning, BudgetProgress.Calculate(1000m, 800m).Status);
    }

    [Fact]
    public void Month_range_is_first_day_to_first_day_of_next_month()
    {
        Assert.Equal((new DateOnly(2028, 2, 1), new DateOnly(2028, 3, 1)), BudgetProgress.MonthRange(2028, 2));
        Assert.Equal((new DateOnly(2026, 12, 1), new DateOnly(2027, 1, 1)), BudgetProgress.MonthRange(2026, 12));
    }

    [Theory]
    [InlineData("2026-03", true, 2026, 3)]
    [InlineData("2026-13", false, 0, 0)]
    [InlineData("26-03", false, 0, 0)]
    [InlineData("2026-03-01", false, 0, 0)]
    public void Parses_month(string input, bool ok, int year, int month)
    {
        Assert.Equal(ok, BudgetProgress.TryParseMonth(input, out var parsed));
        if (ok)
            Assert.Equal((year, month), parsed);
    }

    [Fact]
    public void Limit_must_be_positive()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => BudgetProgress.Calculate(0m, 10m));
    }
}
