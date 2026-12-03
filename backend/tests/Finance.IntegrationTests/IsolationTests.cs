using System.Net;
using Finance.Api.DTOs;
using Finance.Api.Entities;
using Finance.IntegrationTests.Infrastructure;

namespace Finance.IntegrationTests;

/// <summary>User B must never see or change user A's data, whatever ids B sends.</summary>
[Collection(ApiCollection.Name)]
public sealed class IsolationTests(ApiFactory factory)
{
    private static readonly DateOnly Day = new(2026, 3, 15);

    [Fact]
    public async Task Accounts_categories_and_transactions_of_another_user_are_invisible_and_immutable()
    {
        var alice = await factory.RegisterUserAsync();
        var bob = await factory.RegisterUserAsync();
        var account = await alice.CreateAccountAsync("Alice card", "UAH", 100m);
        var category = await alice.CategoryAsync("Продукти");
        var tx = await alice.AddExpenseAsync(account.Id, 10m, Day);

        Assert.Empty(await bob.Client.GetAsync<List<AccountDto>>("/api/accounts"));
        Assert.DoesNotContain(await bob.Client.GetAsync<List<CategoryDto>>("/api/categories?includeArchived=true"), c => c.Id == category.Id);
        Assert.Equal(0, (await bob.Client.GetAsync<PagedResult<TransactionDto>>("/api/transactions")).TotalCount);
        Assert.Equal(0, (await bob.Client.GetAsync<PagedResult<TransactionDto>>($"/api/transactions?accountId={account.Id}")).TotalCount);

        Assert.Equal(HttpStatusCode.NotFound, (await bob.Client.GetAsync($"/api/accounts/{account.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.Client.GetAsync($"/api/transactions/{tx.Transaction.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.Client.PutJsonAsync($"/api/accounts/{account.Id}",
            new UpdateAccountRequest("hacked", AccountType.Cash, "UAH", 0m, false))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.Client.PutJsonAsync($"/api/categories/{category.Id}",
            new UpdateCategoryRequest("hacked", null, null, false))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.Client.DeleteAsync($"/api/categories/{category.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.Client.DeleteAsync($"/api/accounts/{account.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.Client.DeleteAsync($"/api/transactions/{tx.Transaction.Id}")).StatusCode);

        // Bob cannot book an operation on Alice's account or category.
        var bobAccount = await bob.CreateAccountAsync();
        var onAliceAccount = await bob.AddTransactionAsync(TransactionType.Expense, account.Id, 1m, Day, (await bob.CategoryAsync("Продукти")).Id);
        Assert.Equal(HttpStatusCode.BadRequest, onAliceAccount.StatusCode);
        var withAliceCategory = await bob.AddTransactionAsync(TransactionType.Expense, bobAccount.Id, 1m, Day, category.Id);
        Assert.Equal(HttpStatusCode.BadRequest, withAliceCategory.StatusCode);
        var transferToAlice = await bob.AddTransactionAsync(TransactionType.Transfer, bobAccount.Id, 1m, Day, toAccountId: account.Id);
        Assert.Equal(HttpStatusCode.BadRequest, transferToAlice.StatusCode);
        var moveToAlice = await bob.Client.DeleteAsync($"/api/categories/{(await bob.CategoryAsync("Розваги")).Id}?moveTo={category.Id}");
        Assert.Equal(HttpStatusCode.BadRequest, moveToAlice.StatusCode);

        // Alice's data is untouched.
        var aliceAccounts = await alice.Client.GetAsync<List<AccountDto>>("/api/accounts");
        Assert.Equal(90m, Assert.Single(aliceAccounts).Balance);
        Assert.Equal("Alice card", aliceAccounts[0].Name);
    }

    [Fact]
    public async Task Analytics_endpoints_only_aggregate_the_current_users_data()
    {
        var alice = await factory.RegisterUserAsync();
        var bob = await factory.RegisterUserAsync();
        var account = await alice.CreateAccountAsync("Alice card", "UAH", 1_000m);
        await alice.AddIncomeAsync(account.Id, 500m, Day);
        await alice.AddExpenseAsync(account.Id, 200m, Day);
        const string period = "from=2026-03-01&to=2026-03-31";

        var aliceSummary = await alice.Client.GetAsync<AnalyticsSummaryDto>($"/api/analytics/summary?{period}");
        Assert.Equal((500m, 200m, 1_300m), (aliceSummary.Income, aliceSummary.Expense, aliceSummary.TotalBalance));

        var summary = await bob.Client.GetAsync<AnalyticsSummaryDto>($"/api/analytics/summary?{period}");
        Assert.Equal((0m, 0m, 0m, 0), (summary.Income, summary.Expense, summary.TotalBalance, summary.TransactionCount));
        Assert.Empty(await bob.Client.GetAsync<List<CategoryBreakdownDto>>($"/api/analytics/categories?{period}"));
        Assert.Empty(await bob.Client.GetAsync<List<CategoryBreakdownDto>>($"/api/analytics/categories?{period}&type=Income"));
        var series = await bob.Client.GetAsync<TimeseriesDto>($"/api/analytics/timeseries?{period}&granularity=Day");
        Assert.All(series.Points, p => Assert.Equal((0m, 0m), (p.Income, p.Expense)));
        Assert.Empty(await bob.Client.GetAsync<List<TopExpenseDto>>($"/api/analytics/top-expenses?{period}"));
    }
}
