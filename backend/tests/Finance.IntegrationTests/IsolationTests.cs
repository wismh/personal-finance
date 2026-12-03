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
}
