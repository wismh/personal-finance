using System.Net;
using System.Net.Http.Json;
using Finance.Api.Data;
using Finance.Api.DTOs;
using Finance.Api.Entities;
using Finance.Api.Services;
using Finance.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Finance.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class TransactionsTests(ApiFactory factory)
{
    private static readonly DateOnly Day = new(2026, 3, 15);

    [Fact]
    public async Task Balance_is_computed_from_initial_balance_income_expenses_and_transfers()
    {
        var user = await factory.RegisterUserAsync();
        var card = await user.CreateAccountAsync("Картка", "UAH", 1000m);
        var cash = await user.CreateAccountAsync("Готівка", "UAH", 0m, AccountType.Cash);

        await user.AddIncomeAsync(card.Id, 25_000m, Day);
        await user.AddExpenseAsync(card.Id, 1_234.56m, Day);
        await user.AddTransferAsync(card.Id, cash.Id, 2_000m, Day);

        var accounts = await user.Client.GetAsync<List<AccountDto>>("/api/accounts");
        Assert.Equal(1000m + 25_000m - 1_234.56m - 2_000m, accounts.Single(a => a.Id == card.Id).Balance);
        Assert.Equal(2_000m, accounts.Single(a => a.Id == cash.Id).Balance);
        Assert.True(accounts.Single(a => a.Id == cash.Id).HasTransactions);
    }

    [Fact]
    public async Task Transfer_between_currencies_uses_both_amounts_and_requires_the_received_amount()
    {
        var user = await factory.RegisterUserAsync();
        var uah = await user.CreateAccountAsync("Гривня", "UAH", 50_000m);
        var usd = await user.CreateAccountAsync("Долар", "USD", 0m, AccountType.Savings);

        var missing = await user.AddTransactionAsync(TransactionType.Transfer, uah.Id, 4_150m, Day, toAccountId: usd.Id);
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        var problem = await missing.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.True(problem!.Errors.ContainsKey("toAmount"));

        var transfer = await user.AddTransferAsync(uah.Id, usd.Id, 4_150m, Day, toAmount: 100m);
        Assert.Equal(TransactionType.Transfer, transfer.Transaction.Type);
        Assert.Equal("USD", transfer.Transaction.ToCurrency);

        var accounts = await user.Client.GetAsync<List<AccountDto>>("/api/accounts");
        Assert.Equal(45_850m, accounts.Single(a => a.Id == uah.Id).Balance);
        Assert.Equal(100m, accounts.Single(a => a.Id == usd.Id).Balance);
    }

    [Fact]
    public async Task Same_currency_transfer_fills_received_amount_and_rejects_same_account()
    {
        var user = await factory.RegisterUserAsync();
        var a = await user.CreateAccountAsync("A");
        var b = await user.CreateAccountAsync("B");

        var transfer = await user.AddTransferAsync(a.Id, b.Id, 300m, Day);
        Assert.Equal(300m, transfer.Transaction.ToAmount);

        var same = await user.AddTransactionAsync(TransactionType.Transfer, a.Id, 10m, Day, toAccountId: a.Id);
        var problem = await same.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal("Оберіть різні рахунки для переказу", problem!.Errors["toAccountId"][0]);
    }

    [Fact]
    public async Task Expense_making_balance_negative_returns_a_warning_except_for_credit_cards()
    {
        var user = await factory.RegisterUserAsync();
        var debit = await user.CreateAccountAsync("Дебет", "UAH", 100m);
        var credit = await user.CreateAccountAsync("Кредитка", "UAH", 0m, AccountType.CreditCard);

        var negative = await user.AddExpenseAsync(debit.Id, 150m, Day);
        Assert.Equal([TransactionService.NegativeBalanceWarning], negative.Warnings);

        var onCredit = await user.AddExpenseAsync(credit.Id, 500m, Day);
        Assert.Empty(onCredit.Warnings);
    }

    [Fact]
    public async Task Category_must_match_transaction_type_and_archived_account_is_rejected_for_new_operations()
    {
        var user = await factory.RegisterUserAsync();
        var account = await user.CreateAccountAsync();
        var salary = await user.CategoryAsync("Зарплата");

        var mismatch = await user.AddTransactionAsync(TransactionType.Expense, account.Id, 10m, Day, salary.Id);
        Assert.Equal(HttpStatusCode.BadRequest, mismatch.StatusCode);

        var existing = await user.AddExpenseAsync(account.Id, 10m, Day);
        await user.Client.PutAsync<AccountDto>($"/api/accounts/{account.Id}",
            new UpdateAccountRequest(account.Name, account.Type, account.Currency, account.InitialBalance, IsArchived: true));

        var onArchived = await user.AddTransactionAsync(TransactionType.Expense, account.Id, 10m, Day, (await user.CategoryAsync("Продукти")).Id);
        Assert.Equal(HttpStatusCode.BadRequest, onArchived.StatusCode);

        // Editing an old operation on the archived account is still allowed.
        var groceries = await user.CategoryAsync("Продукти");
        var edit = await user.Client.PutJsonAsync($"/api/transactions/{existing.Transaction.Id}",
            new SaveTransactionRequest(TransactionType.Expense, account.Id, null, groceries.Id, 12m, null, Day, "edited"));
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
    }

    [Fact]
    public async Task Account_currency_is_locked_after_first_transaction()
    {
        var user = await factory.RegisterUserAsync();
        var account = await user.CreateAccountAsync(currency: "UAH");

        var changed = await user.Client.PutAsync<AccountDto>($"/api/accounts/{account.Id}",
            new UpdateAccountRequest("Картка", AccountType.DebitCard, "USD", 0m, false));
        Assert.Equal("USD", changed.Currency);

        await user.AddExpenseAsync(account.Id, 1m, Day);
        var locked = await user.Client.PutJsonAsync($"/api/accounts/{account.Id}",
            new UpdateAccountRequest("Картка", AccountType.DebitCard, "EUR", 0m, false));
        Assert.Equal(HttpStatusCode.BadRequest, locked.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await user.Client.DeleteAsync($"/api/accounts/{account.Id}")).StatusCode);
    }

    [Fact]
    public async Task List_filters_searches_sorts_and_pages()
    {
        var user = await factory.RegisterUserAsync();
        var card = await user.CreateAccountAsync("Картка", "UAH", 10_000m);
        var cash = await user.CreateAccountAsync("Готівка", "UAH", 0m, AccountType.Cash);
        for (var i = 1; i <= 25; i++)
            await user.AddExpenseAsync(card.Id, i, Day.AddDays(-i), description: i % 5 == 0 ? $"Сільпо 50% #{i}" : $"Покупка {i}");
        await user.AddIncomeAsync(card.Id, 500m, Day);
        await user.AddTransferAsync(card.Id, cash.Id, 100m, Day);

        var page1 = await user.Client.GetAsync<PagedResult<TransactionDto>>("/api/transactions?pageSize=10");
        Assert.Equal(27, page1.TotalCount);
        Assert.Equal(10, page1.Items.Count);
        Assert.True(page1.Items.Zip(page1.Items.Skip(1)).All(p => p.First.Date >= p.Second.Date));

        var page3 = await user.Client.GetAsync<PagedResult<TransactionDto>>("/api/transactions?pageSize=10&page=3");
        Assert.Equal(7, page3.Items.Count);

        var expenses = await user.Client.GetAsync<PagedResult<TransactionDto>>("/api/transactions?type=Expense&sort=Amount&desc=true&pageSize=3");
        Assert.Equal(25, expenses.TotalCount);
        Assert.Equal([25m, 24m, 23m], expenses.Items.Select(t => t.Amount));

        var search = await user.Client.GetAsync<PagedResult<TransactionDto>>("/api/transactions?search=" + Uri.EscapeDataString("сільпо 50%"));
        Assert.Equal(5, search.TotalCount);

        var range = await user.Client.GetAsync<PagedResult<TransactionDto>>($"/api/transactions?from={Day.AddDays(-3):yyyy-MM-dd}&to={Day.AddDays(-1):yyyy-MM-dd}");
        Assert.Equal(3, range.TotalCount);

        var byCash = await user.Client.GetAsync<PagedResult<TransactionDto>>($"/api/transactions?accountId={cash.Id}");
        Assert.Equal(TransactionType.Transfer, Assert.Single(byCash.Items).Type);
    }

    [Fact]
    public async Task Database_check_constraints_reject_invalid_rows_even_without_the_api()
    {
        var user = await factory.RegisterUserAsync();
        var account = await user.CreateAccountAsync();
        var groceries = await user.CategoryAsync("Продукти");

        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();

        async Task<string?> InsertAsync(string type, decimal amount, Guid? categoryId, Guid? toAccountId, decimal? toAmount)
        {
            await using var cmd = new NpgsqlCommand("""
                INSERT INTO transactions (id, user_id, type, account_id, to_account_id, category_id, amount, to_amount, date, created_at)
                VALUES (gen_random_uuid(), @user, @type, @account, @to, @category, @amount, @toAmount, DATE '2026-03-01', now())
                """, connection);
            cmd.Parameters.AddWithValue("user", user.User.Id);
            cmd.Parameters.AddWithValue("type", type);
            cmd.Parameters.AddWithValue("account", account.Id);
            cmd.Parameters.AddWithValue("to", (object?)toAccountId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("category", (object?)categoryId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("amount", amount);
            cmd.Parameters.AddWithValue("toAmount", (object?)toAmount ?? DBNull.Value);
            try
            {
                await cmd.ExecuteNonQueryAsync();
                return null;
            }
            catch (PostgresException ex)
            {
                return ex.ConstraintName;
            }
        }

        Assert.Equal("ck_transactions_amount_positive", await InsertAsync("Expense", 0m, groceries.Id, null, null));
        Assert.Equal("ck_transactions_amount_positive", await InsertAsync("Expense", -5m, groceries.Id, null, null));
        Assert.Equal("ck_transactions_shape", await InsertAsync("Expense", 5m, null, null, null));
        Assert.Equal("ck_transactions_shape", await InsertAsync("Transfer", 5m, null, account.Id, 5m));
        Assert.Equal("ck_transactions_shape", await InsertAsync("Transfer", 5m, groceries.Id, Guid.NewGuid(), 5m));
        Assert.Null(await InsertAsync("Expense", 5m, groceries.Id, null, null));
    }

    [Fact]
    public async Task Database_rejects_a_transaction_pointing_at_another_users_account()
    {
        var alice = await factory.RegisterUserAsync();
        var bob = await factory.RegisterUserAsync();
        var aliceAccount = await alice.CreateAccountAsync();
        var bobCategory = await bob.CategoryAsync("Продукти");

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var ex = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO transactions (id, user_id, type, account_id, category_id, amount, date, created_at)
            VALUES (gen_random_uuid(), {bob.User.Id}, 'Expense', {aliceAccount.Id}, {bobCategory.Id}, 10, DATE '2026-03-01', now())
            """));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, ex.SqlState);
    }
}
