using System.Net;
using Finance.Api.DTOs;
using Finance.IntegrationTests.Infrastructure;

namespace Finance.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class AnalyticsTests(ApiFactory factory) : IAsyncLifetime
{
    private const string February = "from=2026-02-01&to=2026-02-28";

    public ValueTask InitializeAsync() => new(TestRates.SeedAsync(factory));

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    /// <summary>
    /// February 2026 (USD = 40 UAH): salary 30 000 UAH + 500 USD; expenses 6 000 UAH food, 100 USD food, 2 000 UAH cafe;
    /// a transfer and a March expense must not count anywhere.
    /// </summary>
    private async Task<TestUser> UserWithFebruaryAsync()
    {
        var user = await factory.RegisterUserAsync("UAH");
        var uah = await user.CreateAccountAsync("Гривня", "UAH", 50_000m);
        var usd = await user.CreateAccountAsync("Долар", "USD", 1_000m);
        await user.AddIncomeAsync(uah.Id, 30_000m, new DateOnly(2026, 2, 5));
        await user.AddIncomeAsync(usd.Id, 500m, new DateOnly(2026, 2, 6), "Фриланс");
        await user.AddExpenseAsync(uah.Id, 6_000m, new DateOnly(2026, 2, 10), description: "Сільпо");
        await user.AddExpenseAsync(usd.Id, 100m, new DateOnly(2026, 2, 20), description: "Amazon");
        await user.AddExpenseAsync(uah.Id, 2_000m, new DateOnly(2026, 2, 20), "Кафе та ресторани");
        await user.AddTransferAsync(uah.Id, usd.Id, 8_200m, new DateOnly(2026, 2, 15), toAmount: 200m);
        await user.AddExpenseAsync(uah.Id, 9_999m, new DateOnly(2026, 3, 1));
        return user;
    }

    [Fact]
    public async Task Summary_converts_to_base_currency_and_excludes_transfers()
    {
        var user = await UserWithFebruaryAsync();

        var summary = await user.Client.GetAsync<AnalyticsSummaryDto>($"/api/analytics/summary?{February}");

        Assert.Equal(50_000m, summary.Income);   // 30 000 + 500 × 40
        Assert.Equal(12_000m, summary.Expense);  // 6 000 + 100 × 40 + 2 000
        Assert.Equal(38_000m, summary.Net);
        Assert.Equal(5, summary.TransactionCount);
        Assert.False(summary.MissingRates);
        Assert.Equal("UAH", summary.BaseCurrency);
    }

    [Fact]
    public async Task Category_breakdown_has_shares_that_add_up_to_100()
    {
        var user = await UserWithFebruaryAsync();

        var expenses = await user.Client.GetAsync<List<CategoryBreakdownDto>>($"/api/analytics/categories?{February}");
        var income = await user.Client.GetAsync<List<CategoryBreakdownDto>>($"/api/analytics/categories?{February}&type=Income");

        Assert.Collection(expenses,
            food => { Assert.Equal("Продукти", food.Name); Assert.Equal(10_000m, food.Amount); Assert.Equal(83.3m, food.Percent); Assert.Equal(2, food.Count); },
            cafe => { Assert.Equal("Кафе та ресторани", cafe.Name); Assert.Equal(2_000m, cafe.Amount); Assert.Equal(16.7m, cafe.Percent); });
        Assert.Equal(["Зарплата", "Фриланс"], income.Select(c => c.Name));
        Assert.Equal(100m, expenses.Sum(c => c.Percent));
        Assert.Equal(HttpStatusCode.BadRequest, (await user.Client.GetAsync($"/api/analytics/categories?{February}&type=Transfer")).StatusCode);
    }

    [Fact]
    public async Task Timeseries_fills_empty_periods_with_zeros()
    {
        var user = await UserWithFebruaryAsync();

        var monthly = await user.Client.GetAsync<TimeseriesDto>("/api/analytics/timeseries?from=2026-01-01&to=2026-03-31&granularity=Month");
        var daily = await user.Client.GetAsync<TimeseriesDto>($"/api/analytics/timeseries?{February}&granularity=Day");

        Assert.Equal([new DateOnly(2026, 1, 1), new DateOnly(2026, 2, 1), new DateOnly(2026, 3, 1)], monthly.Points.Select(p => p.Period));
        Assert.Equal((0m, 0m), (monthly.Points[0].Income, monthly.Points[0].Expense));
        Assert.Equal((50_000m, 12_000m), (monthly.Points[1].Income, monthly.Points[1].Expense));
        Assert.Equal(9_999m, monthly.Points[2].Expense);
        Assert.Equal(28, daily.Points.Count);
        Assert.Equal(6_000m, daily.Points.Single(p => p.Period == new DateOnly(2026, 2, 20)).Expense); // 4 000 + 2 000
        Assert.Equal(HttpStatusCode.BadRequest,
            (await user.Client.GetAsync("/api/analytics/timeseries?from=2024-01-01&to=2026-01-01&granularity=Day")).StatusCode);
    }

    [Fact]
    public async Task Top_expenses_are_ranked_in_base_currency()
    {
        var user = await UserWithFebruaryAsync();

        var top = await user.Client.GetAsync<List<TopExpenseDto>>($"/api/analytics/top-expenses?{February}");

        Assert.Equal(["Сільпо", "Amazon", null], top.Select(t => t.Description));
        Assert.Equal((100m, "USD", 4_000m), (top[1].Amount, top[1].Currency, top[1].AmountInBase));
    }

    [Fact]
    public async Task Invalid_period_is_rejected()
    {
        var user = await factory.RegisterUserAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await user.Client.GetAsync("/api/analytics/summary?from=2026-03-01&to=2026-02-01")).StatusCode);
    }
}
