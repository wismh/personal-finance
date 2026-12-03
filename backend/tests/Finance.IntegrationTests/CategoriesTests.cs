using System.Net;
using Finance.Api.DTOs;
using Finance.Api.Entities;
using Finance.IntegrationTests.Infrastructure;

namespace Finance.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class CategoriesTests(ApiFactory factory)
{
    private static readonly DateOnly Day = new(2026, 3, 15);

    private static async Task<DeleteCategoryResult> DeleteAsync(TestUser user, Guid id, Guid? moveTo = null)
    {
        var url = $"/api/categories/{id}" + (moveTo is null ? "" : $"?moveTo={moveTo}");
        return await (await user.Client.DeleteAsync(url)).ReadAsync<DeleteCategoryResult>();
    }

    [Fact]
    public async Task Unused_category_is_deleted()
    {
        var user = await factory.RegisterUserAsync();
        var created = await user.Client.PostAsync<CategoryDto>("/api/categories", new CreateCategoryRequest("Хобі", CategoryType.Expense, "🎨", "#123ABC"));

        var result = await DeleteAsync(user, created.Id);

        Assert.Equal(CategoryDeleteOutcome.Deleted, result.Outcome);
        var all = await user.Client.GetAsync<List<CategoryDto>>("/api/categories?includeArchived=true");
        Assert.DoesNotContain(all, c => c.Id == created.Id);
    }

    [Fact]
    public async Task Used_category_is_archived_and_hidden_from_selection_but_kept_in_history()
    {
        var user = await factory.RegisterUserAsync();
        var account = await user.CreateAccountAsync();
        var tx = await user.AddExpenseAsync(account.Id, 50m, Day, "Розваги");
        var fun = await user.CategoryAsync("Розваги");

        var result = await DeleteAsync(user, fun.Id);

        Assert.Equal(CategoryDeleteOutcome.Archived, result.Outcome);
        Assert.DoesNotContain(await user.Client.GetAsync<List<CategoryDto>>("/api/categories"), c => c.Id == fun.Id);
        Assert.Contains(await user.Client.GetAsync<List<CategoryDto>>("/api/categories?includeArchived=true"), c => c.Id == fun.Id && c.IsArchived);
        Assert.Equal("Розваги", (await user.Client.GetAsync<TransactionDto>($"/api/transactions/{tx.Transaction.Id}")).CategoryName);

        var newOnArchived = await user.AddTransactionAsync(TransactionType.Expense, account.Id, 5m, Day, fun.Id);
        Assert.Equal(HttpStatusCode.BadRequest, newOnArchived.StatusCode);
    }

    [Fact]
    public async Task Transactions_can_be_moved_to_a_category_of_the_same_type_before_deleting()
    {
        var user = await factory.RegisterUserAsync();
        var account = await user.CreateAccountAsync();
        await user.AddExpenseAsync(account.Id, 10m, Day, "Кафе та ресторани");
        await user.AddExpenseAsync(account.Id, 20m, Day, "Кафе та ресторани");
        var cafe = await user.CategoryAsync("Кафе та ресторани");
        var food = await user.CategoryAsync("Продукти");
        var salary = await user.CategoryAsync("Зарплата");

        var wrongType = await user.Client.DeleteAsync($"/api/categories/{cafe.Id}?moveTo={salary.Id}");
        Assert.Equal(HttpStatusCode.BadRequest, wrongType.StatusCode);

        var result = await DeleteAsync(user, cafe.Id, food.Id);

        Assert.Equal(new DeleteCategoryResult(CategoryDeleteOutcome.Moved, 2), result);
        var moved = await user.Client.GetAsync<PagedResult<TransactionDto>>($"/api/transactions?categoryId={food.Id}");
        Assert.Equal(2, moved.TotalCount);
    }
}
