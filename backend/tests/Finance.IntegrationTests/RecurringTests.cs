using System.Net;
using Finance.Api.Common;
using Finance.Api.Domain;
using Finance.Api.DTOs;
using Finance.Api.Entities;
using Finance.IntegrationTests.Infrastructure;
using Npgsql;

namespace Finance.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class RecurringTests(ApiFactory factory)
{
    private static DateOnly Today => TimeZones.Today(TimeProvider.System, "Europe/Kyiv");

    private static Task<RecurringTemplateDto> CreateAsync(TestUser user, Guid accountId, Guid categoryId, DateOnly start,
        RecurrenceFrequency frequency = RecurrenceFrequency.Monthly, decimal amount = 199m) =>
        user.Client.PostAsync<RecurringTemplateDto>("/api/recurring",
            new CreateRecurringRequest(TransactionType.Expense, accountId, categoryId, amount, "Підписка", frequency, start));

    private static async Task<List<TransactionDto>> RecurringOperationsAsync(TestUser user)
    {
        var page = await user.Client.GetAsync<PagedResult<TransactionDto>>("/api/transactions?pageSize=100&from=2000-01-01&to=2100-01-01");
        return page.Items.Where(t => t.IsRecurring).ToList();
    }

    /// <summary>Simulates a job that has not run for a while by moving the template's next run back.</summary>
    private async Task RewindAsync(Guid templateId, DateOnly nextRunDate)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        await using var cmd = new NpgsqlCommand("UPDATE recurring_templates SET next_run_date = @d WHERE id = @id", connection);
        cmd.Parameters.AddWithValue("d", nextRunDate);
        cmd.Parameters.AddWithValue("id", templateId);
        await cmd.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task Template_starting_today_is_booked_at_once_and_only_once()
    {
        var user = await factory.RegisterUserAsync();
        var account = await user.CreateAccountAsync();
        var category = await user.CategoryAsync("Підписки");

        var template = await CreateAsync(user, account.Id, category.Id, Today);
        var rerun = await user.Client.PostAsync<RunRecurringResult>("/api/recurring/run", new { });

        Assert.Equal(0, rerun.Created);
        var booked = Assert.Single(await RecurringOperationsAsync(user));
        Assert.Equal(Today, booked.Date);
        Assert.Equal(199m, booked.Amount);
        Assert.Equal(RecurrenceCalculator.NextAfter(Today, RecurrenceFrequency.Monthly, Today), template.NextRunDate);
    }

    [Fact]
    public async Task Missed_runs_are_caught_up_and_running_twice_creates_no_duplicates()
    {
        var user = await factory.RegisterUserAsync();
        var account = await user.CreateAccountAsync();
        var category = await user.CategoryAsync("Підписки");
        var start = Today.AddDays(-36);
        var template = await CreateAsync(user, account.Id, category.Id, start, RecurrenceFrequency.Weekly);
        Assert.Empty(await RecurringOperationsAsync(user)); // a past start is not back-filled on creation

        await RewindAsync(template.Id, start);
        var first = await user.Client.PostAsync<RunRecurringResult>("/api/recurring/run", new { });
        // A second run racing the first one: rewind again so it tries the same dates.
        await RewindAsync(template.Id, start);
        var second = await user.Client.PostAsync<RunRecurringResult>("/api/recurring/run", new { });

        Assert.Equal(6, first.Created); // start, +1w … +5w (= yesterday)
        Assert.Equal(0, second.Created);
        var dates = (await RecurringOperationsAsync(user)).Select(t => t.Date).Order().ToList();
        Assert.Equal(Enumerable.Range(0, 6).Select(i => start.AddDays(7 * i)), dates);
        var balance = (await user.Client.GetAsync<AccountDto>($"/api/accounts/{account.Id}")).Balance;
        Assert.Equal(account.InitialBalance - 6 * 199m, balance);
    }

    [Fact]
    public async Task Paused_template_and_template_on_archived_account_are_skipped()
    {
        var user = await factory.RegisterUserAsync();
        var account = await user.CreateAccountAsync();
        var category = await user.CategoryAsync("Підписки");
        var start = Today.AddDays(-14);
        var template = await CreateAsync(user, account.Id, category.Id, start, RecurrenceFrequency.Weekly);

        await user.Client.PutAsync<RecurringTemplateDto>($"/api/recurring/{template.Id}",
            new UpdateRecurringRequest(account.Id, category.Id, 199m, null, IsActive: false));
        await RewindAsync(template.Id, start);
        Assert.Equal(0, (await user.Client.PostAsync<RunRecurringResult>("/api/recurring/run", new { })).Created);

        var archivedAccount = await user.CreateAccountAsync("Стара");
        var other = await CreateAsync(user, archivedAccount.Id, category.Id, start, RecurrenceFrequency.Weekly);
        (await user.Client.PutJsonAsync($"/api/accounts/{archivedAccount.Id}",
            new UpdateAccountRequest("Стара", AccountType.DebitCard, "UAH", 0m, IsArchived: true))).EnsureSuccessStatusCode();
        await RewindAsync(other.Id, start);
        Assert.Equal(0, (await user.Client.PostAsync<RunRecurringResult>("/api/recurring/run", new { })).Created);
    }

    [Fact]
    public async Task Category_with_a_template_is_archived_not_deleted_and_moves_with_move_to()
    {
        var user = await factory.RegisterUserAsync();
        var account = await user.CreateAccountAsync();
        var subscriptions = await user.CategoryAsync("Підписки");
        var food = await user.CategoryAsync("Продукти");
        var template = await CreateAsync(user, account.Id, subscriptions.Id, Today.AddDays(3));

        var moved = await (await user.Client.DeleteAsync($"/api/categories/{subscriptions.Id}?moveTo={food.Id}")).ReadAsync<DeleteCategoryResult>();
        Assert.Equal(CategoryDeleteOutcome.Moved, moved.Outcome);
        Assert.Equal(food.Id, Assert.Single(await user.Client.GetAsync<List<RecurringTemplateDto>>("/api/recurring")).CategoryId);

        var archived = await (await user.Client.DeleteAsync($"/api/categories/{food.Id}")).ReadAsync<DeleteCategoryResult>();
        Assert.Equal(CategoryDeleteOutcome.Archived, archived.Outcome);

        var deleteAccount = await user.Client.DeleteAsync($"/api/accounts/{account.Id}");
        Assert.Equal(HttpStatusCode.Conflict, deleteAccount.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await user.Client.DeleteAsync($"/api/recurring/{template.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await user.Client.DeleteAsync($"/api/accounts/{account.Id}")).StatusCode);
    }

    [Fact]
    public async Task Templates_are_isolated_between_users()
    {
        var owner = await factory.RegisterUserAsync();
        var intruder = await factory.RegisterUserAsync();
        var account = await owner.CreateAccountAsync();
        var template = await CreateAsync(owner, account.Id, (await owner.CategoryAsync("Підписки")).Id, Today.AddDays(2));

        Assert.Empty(await intruder.Client.GetAsync<List<RecurringTemplateDto>>("/api/recurring"));
        Assert.Equal(HttpStatusCode.NotFound, (await intruder.Client.DeleteAsync($"/api/recurring/{template.Id}")).StatusCode);
        var foreignAccount = await intruder.Client.PostJsonAsync("/api/recurring",
            new CreateRecurringRequest(TransactionType.Expense, account.Id, (await intruder.CategoryAsync("Підписки")).Id, 1m, null, RecurrenceFrequency.Weekly, Today));
        Assert.Equal(HttpStatusCode.BadRequest, foreignAccount.StatusCode);
    }
}
