using Finance.Api.DTOs;
using Finance.Api.Entities;
using Finance.Api.Validators;

namespace Finance.UnitTests.Transactions;

public sealed class TransactionValidatorTests
{
    private static readonly DateOnly Day = new(2026, 3, 1);
    private static readonly Guid UserId = Guid.NewGuid();

    private static Account NewAccount(string currency = "UAH", bool archived = false) => new()
    {
        Id = Guid.NewGuid(),
        UserId = UserId,
        Name = "A",
        Currency = currency,
        IsArchived = archived,
    };

    private static Category NewCategory(CategoryType type, bool archived = false) => new()
    {
        Id = Guid.NewGuid(),
        UserId = UserId,
        Name = "C",
        Type = type,
        IsArchived = archived,
    };

    private static SaveTransactionRequest Expense(Guid account, Guid category, decimal amount = 10m) =>
        new(TransactionType.Expense, account, null, category, amount, null, Day, null);

    private static SaveTransactionRequest Transfer(Guid from, Guid to, decimal amount = 10m, decimal? toAmount = null) =>
        new(TransactionType.Transfer, from, to, null, amount, toAmount, Day, null);

    private static IEnumerable<string> Errors(SaveTransactionRequest request) =>
        new SaveTransactionRequestValidator().Validate(request).Errors.Select(e => e.ErrorMessage);

    private static IEnumerable<string> Errors(TransactionReferences refs) =>
        new TransactionReferencesValidator().Validate(refs).Errors.Select(e => e.ErrorMessage);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Amount_must_be_positive(decimal amount)
    {
        Assert.Contains(TransactionMessages.AmountPositive, Errors(Expense(Guid.NewGuid(), Guid.NewGuid(), amount)));
    }

    [Fact]
    public void Amount_with_more_than_two_decimals_is_rejected()
    {
        Assert.NotEmpty(Errors(Expense(Guid.NewGuid(), Guid.NewGuid(), 1.005m)));
        Assert.Empty(Errors(Expense(Guid.NewGuid(), Guid.NewGuid(), 1.05m)));
    }

    [Fact]
    public void Transfer_to_the_same_account_is_rejected()
    {
        var id = Guid.NewGuid();
        Assert.Contains(TransactionMessages.SameAccount, Errors(Transfer(id, id)));
    }

    [Fact]
    public void Transfer_cannot_have_category_and_expense_needs_one()
    {
        var transferWithCategory = Transfer(Guid.NewGuid(), Guid.NewGuid()) with { CategoryId = Guid.NewGuid() };
        Assert.NotEmpty(Errors(transferWithCategory));

        var expenseWithoutCategory = new SaveTransactionRequest(TransactionType.Expense, Guid.NewGuid(), null, null, 5m, null, Day, null);
        Assert.Contains(TransactionMessages.CategoryRequired, Errors(expenseWithoutCategory));

        var expenseWithTarget = Expense(Guid.NewGuid(), Guid.NewGuid()) with { ToAccountId = Guid.NewGuid() };
        Assert.NotEmpty(Errors(expenseWithTarget));
    }

    [Fact]
    public void Category_of_the_wrong_type_is_rejected()
    {
        var account = NewAccount();
        var income = NewCategory(CategoryType.Income);

        Assert.Contains(TransactionMessages.CategoryTypeMismatch,
            Errors(new TransactionReferences(Expense(account.Id, income.Id), account, null, income)));
    }

    [Fact]
    public void Archived_account_is_rejected_for_new_operations_but_allowed_when_editing_an_old_one()
    {
        var archived = NewAccount(archived: true);
        var category = NewCategory(CategoryType.Expense);
        var request = Expense(archived.Id, category.Id);

        Assert.Contains(TransactionMessages.ArchivedAccount, Errors(new TransactionReferences(request, archived, null, category)));

        var existing = new Transaction { AccountId = archived.Id, CategoryId = category.Id };
        Assert.Empty(Errors(new TransactionReferences(request, archived, null, category, existing)));
    }

    [Fact]
    public void Archived_category_is_rejected_for_new_operations()
    {
        var account = NewAccount();
        var archived = NewCategory(CategoryType.Expense, archived: true);

        Assert.Contains(TransactionMessages.ArchivedCategory,
            Errors(new TransactionReferences(Expense(account.Id, archived.Id), account, null, archived)));
    }

    [Fact]
    public void Missing_account_or_category_means_not_found()
    {
        var request = Expense(Guid.NewGuid(), Guid.NewGuid());
        var errors = Errors(new TransactionReferences(request, null, null, null)).ToList();

        Assert.Contains(TransactionMessages.AccountNotFound, errors);
        Assert.Contains(TransactionMessages.CategoryNotFound, errors);
    }

    [Fact]
    public void Cross_currency_transfer_requires_received_amount_and_same_currency_requires_equal_amounts()
    {
        var uah = NewAccount("UAH");
        var usd = NewAccount("USD");
        var uah2 = NewAccount("UAH");

        Assert.Contains(TransactionMessages.ToAmountRequired, Errors(new TransactionReferences(Transfer(uah.Id, usd.Id), uah, usd, null)));
        Assert.Empty(Errors(new TransactionReferences(Transfer(uah.Id, usd.Id, 4150m, 100m), uah, usd, null)));

        Assert.Empty(Errors(new TransactionReferences(Transfer(uah.Id, uah2.Id, 10m), uah, uah2, null)));
        Assert.Contains(TransactionMessages.ToAmountMustMatch, Errors(new TransactionReferences(Transfer(uah.Id, uah2.Id, 10m, 11m), uah, uah2, null)));
    }

    [Fact]
    public void Errors_are_reported_under_request_field_names()
    {
        var uah = NewAccount("UAH");
        var usd = NewAccount("USD");
        var result = new TransactionReferencesValidator().Validate(new TransactionReferences(Transfer(uah.Id, usd.Id), uah, usd, null));

        Assert.Equal("toAmount", Assert.Single(Finance.Api.Common.ValidationExtensions.ToErrorDictionary(result).Keys));
    }
}
