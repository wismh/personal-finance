using System.Net;
using Dapper;
using Finance.Api.Domain;
using Finance.Api.DTOs;
using Finance.Api.Entities;
using Finance.Api.Repositories;
using Finance.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Finance.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class BudgetsAndDashboardTests(ApiFactory factory) : IAsyncLifetime
{
    public ValueTask InitializeAsync() => new(TestRates.SeedAsync(factory));

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Budget_progress_converts_foreign_expenses_at_the_operation_date_and_ignores_transfers_and_other_months()
    {
        var user = await factory.RegisterUserAsync("UAH");
        var uah = await user.CreateAccountAsync("Гривня", "UAH", 100_000m);
        var usd = await user.CreateAccountAsync("Долар", "USD", 1_000m);
        var food = await user.CategoryAsync("Продукти");

        await user.AddExpenseAsync(uah.Id, 6_000m, new DateOnly(2026, 2, 10));
        await user.AddExpenseAsync(usd.Id, 100m, new DateOnly(2026, 2, 20));       // 100 USD × 40 = 4 000 UAH
        await user.AddExpenseAsync(uah.Id, 9_999m, new DateOnly(2026, 3, 1));      // next month
        await user.AddTransferAsync(uah.Id, usd.Id, 4_100m, new DateOnly(2026, 2, 15), toAmount: 100m);

        var created = await user.Client.PostJsonAsync("/api/budgets", new CreateBudgetRequest(food.Id, 12_000m));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var february = await user.Client.GetAsync<BudgetsResponse>("/api/budgets?month=2026-02");
        var budget = Assert.Single(february.Items);
        Assert.Equal(10_000m, budget.Spent);
        Assert.Equal(2_000m, budget.Remaining);
        Assert.Equal(83.3m, budget.Percent);
        Assert.Equal(BudgetStatus.Warning, budget.Status);

        var march = await user.Client.GetAsync<BudgetsResponse>("/api/budgets?month=2026-03");
        Assert.Equal(9_999m, Assert.Single(march.Items).Spent);
    }

    [Fact]
    public async Task Budget_rules_one_per_category_expense_only_and_closed_when_category_is_archived()
    {
        var user = await factory.RegisterUserAsync();
        var account = await user.CreateAccountAsync();
        var fun = await user.CategoryAsync("Розваги");
        var salary = await user.CategoryAsync("Зарплата");

        Assert.Equal(HttpStatusCode.Created, (await user.Client.PostJsonAsync("/api/budgets", new CreateBudgetRequest(fun.Id, 1_000m))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await user.Client.PostJsonAsync("/api/budgets", new CreateBudgetRequest(fun.Id, 2_000m))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await user.Client.PostJsonAsync("/api/budgets", new CreateBudgetRequest(salary.Id, 2_000m))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await user.Client.PostJsonAsync("/api/budgets", new CreateBudgetRequest(fun.Id, 0m))).StatusCode);

        await user.AddExpenseAsync(account.Id, 10m, new DateOnly(2026, 3, 1), "Розваги");
        var deleted = await (await user.Client.DeleteAsync($"/api/categories/{fun.Id}")).ReadAsync<DeleteCategoryResult>();
        Assert.Equal(CategoryDeleteOutcome.Archived, deleted.Outcome);

        Assert.Empty((await user.Client.GetAsync<BudgetsResponse>("/api/budgets?month=2026-03")).Items);
    }

    [Fact]
    public async Task Budgets_can_be_edited_and_deleted_only_by_their_owner()
    {
        var alice = await factory.RegisterUserAsync();
        var bob = await factory.RegisterUserAsync();
        var food = await alice.CategoryAsync("Продукти");
        await alice.Client.PostJsonAsync("/api/budgets", new CreateBudgetRequest(food.Id, 5_000m));
        var budget = Assert.Single((await alice.Client.GetAsync<BudgetsResponse>("/api/budgets")).Items);

        Assert.Empty((await bob.Client.GetAsync<BudgetsResponse>("/api/budgets")).Items);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.Client.PutJsonAsync($"/api/budgets/{budget.Id}", new UpdateBudgetRequest(1m))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.Client.DeleteAsync($"/api/budgets/{budget.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await bob.Client.PostJsonAsync("/api/budgets", new CreateBudgetRequest(food.Id, 1m))).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await alice.Client.PutJsonAsync($"/api/budgets/{budget.Id}", new UpdateBudgetRequest(6_000m))).StatusCode);
        Assert.Equal(6_000m, Assert.Single((await alice.Client.GetAsync<BudgetsResponse>("/api/budgets")).Items).Limit);
        Assert.Equal(HttpStatusCode.NoContent, (await alice.Client.DeleteAsync($"/api/budgets/{budget.Id}")).StatusCode);
    }

    [Fact]
    public async Task Dashboard_totals_are_in_base_currency_and_exclude_transfers()
    {
        var user = await factory.RegisterUserAsync("UAH");
        var uah = await user.CreateAccountAsync("Гривня", "UAH", 10_000m);
        var usd = await user.CreateAccountAsync("Долар", "USD", 0m);
        var eur = await user.CreateAccountAsync("Євро", "EUR", 100m);

        await user.AddIncomeAsync(uah.Id, 30_000m, new DateOnly(2026, 2, 5));
        await user.AddIncomeAsync(usd.Id, 500m, new DateOnly(2026, 2, 6));          // 20 000 UAH at 40
        await user.AddExpenseAsync(eur.Id, 50m, new DateOnly(2026, 2, 7));          // 2 200 UAH at 44
        await user.AddTransferAsync(uah.Id, usd.Id, 8_200m, new DateOnly(2026, 2, 8), toAmount: 200m);

        var dashboard = await user.Client.GetAsync<DashboardDto>("/api/dashboard?month=2026-02");

        Assert.Equal("UAH", dashboard.BaseCurrency);
        Assert.Equal(50_000m, dashboard.Income);
        Assert.Equal(2_200m, dashboard.Expense);
        Assert.Equal(47_800m, dashboard.Net);
        Assert.False(dashboard.MissingRates);

        // Balances: UAH 31 800; USD 700 × 41 (today's rate) = 28 700; EUR 50 × 45 = 2 250.
        Assert.Equal(31_800m + 28_700m + 2_250m, dashboard.TotalBalance);
        Assert.Equal(28_700m, dashboard.Accounts.Single(a => a.Id == usd.Id).BalanceInBase);
        Assert.Equal(700m, dashboard.Accounts.Single(a => a.Id == usd.Id).Balance);
    }

    [Fact]
    public async Task Dashboard_in_usd_base_converts_hryvnia_amounts()
    {
        var user = await factory.RegisterUserAsync("USD");
        var uah = await user.CreateAccountAsync("Гривня", "UAH", 0m);
        await user.AddIncomeAsync(uah.Id, 41_000m, new DateOnly(2026, 3, 5));

        var dashboard = await user.Client.GetAsync<DashboardDto>("/api/dashboard?month=2026-03");

        Assert.Equal(1_000m, dashboard.Income);
        Assert.Equal(1_000m, dashboard.TotalBalance);
        Assert.Equal(HttpStatusCode.BadRequest, (await user.Client.GetAsync("/api/dashboard?month=2026-3x")).StatusCode);
    }

    [Fact]
    public async Task Sql_conversion_function_matches_the_csharp_converter()
    {
        using var scope = factory.Services.CreateScope();
        var converter = await scope.ServiceProvider.GetRequiredService<ExchangeRateRepository>().ConverterForAsync(new DateOnly(2026, 12, 31), CancellationToken.None);
        await using var connection = new NpgsqlConnection(factory.ConnectionString);

        var cases = new (decimal Amount, string From, string To, DateOnly Date)[]
        {
            (100m, "USD", "UAH", new DateOnly(2026, 2, 28)),
            (100m, "USD", "UAH", new DateOnly(2026, 3, 1)),
            (123.45m, "EUR", "USD", new DateOnly(2026, 3, 15)),
            (1000m, "UAH", "EUR", new DateOnly(2025, 6, 1)),
            (0.5m, "UAH", "USD", new DateOnly(2026, 1, 1)),
        };
        foreach (var c in cases)
        {
            var sql = await connection.QuerySingleAsync<decimal>("SELECT convert_amount(@Amount, @From, @To, @Date)",
                new { c.Amount, c.From, c.To, c.Date });
            var csharp = new Finance.Api.Domain.CurrencyConverter(TestRates.All).Convert(c.Amount, c.From, c.To, c.Date);
            Assert.Equal(csharp, sql);
        }
        Assert.NotNull(converter.PivotRate("USD", new DateOnly(2026, 12, 31)));
    }

    [Fact]
    public async Task Rate_upsert_is_idempotent()
    {
        using var scope = factory.Services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<ExchangeRateRepository>();
        var rate = new ExchangeRate { FromCurrency = "CHF", ToCurrency = "UAH", Date = new DateOnly(2026, 4, 1), Rate = 50m, Source = "test" };

        await repo.UpsertAsync([rate], CancellationToken.None);
        await repo.UpsertAsync([rate], CancellationToken.None);
        rate.Rate = 51m;
        await repo.UpsertAsync([rate], CancellationToken.None);

        var latest = await repo.LatestAsync(new DateOnly(2026, 4, 1), CancellationToken.None);
        Assert.Equal(51m, latest.Single(r => r.FromCurrency == "CHF").Rate);
        var missing = await repo.MissingDatesAsync("CHF", new DateOnly(2026, 3, 30), new DateOnly(2026, 4, 1), CancellationToken.None);
        Assert.Equal([new DateOnly(2026, 3, 30), new DateOnly(2026, 3, 31)], missing);
    }
}
