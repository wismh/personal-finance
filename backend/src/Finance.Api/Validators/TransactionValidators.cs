using Finance.Api.Common;
using Finance.Api.DTOs;
using Finance.Api.Entities;
using FluentValidation;

namespace Finance.Api.Validators;

public static class TransactionMessages
{
    public const string AmountPositive = "Сума має бути більшою за нуль";
    public const string SameAccount = "Оберіть різні рахунки для переказу";
    public const string CategoryRequired = "Оберіть категорію";
    public const string ToAccountRequired = "Оберіть рахунок зарахування";
    public const string AccountNotFound = "Рахунок не знайдено";
    public const string CategoryNotFound = "Категорію не знайдено";
    public const string ArchivedAccount = "Архівний рахунок не можна обрати для нової операції";
    public const string ArchivedCategory = "Архівну категорію не можна обрати для нової операції";
    public const string CategoryTypeMismatch = "Категорія не відповідає типу операції";
    public const string ToAmountRequired = "Вкажіть суму зарахування у валюті рахунку отримувача";
    public const string ToAmountMustMatch = "Для переказу в тій самій валюті суми мають збігатися";
}

/// <summary>Shape of the request: rules that need no database.</summary>
public sealed class SaveTransactionRequestValidator : AbstractValidator<SaveTransactionRequest>
{
    public SaveTransactionRequestValidator()
    {
        RuleFor(x => x.Type).IsInEnum().WithMessage("Невідомий тип операції");
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage(TransactionMessages.AmountPositive)
            .Must(Money.IsValid).WithMessage("Сума може мати щонайбільше 2 знаки після коми");
        RuleFor(x => x.AccountId).NotEmpty().WithMessage("Оберіть рахунок");
        RuleFor(x => x.Date).NotEqual(default(DateOnly)).WithMessage("Вкажіть дату");
        RuleFor(x => x.Description).MaximumLength(500);

        When(x => x.Type == TransactionType.Transfer, () =>
        {
            RuleFor(x => x.ToAccountId).NotNull().WithMessage(TransactionMessages.ToAccountRequired)
                .NotEqual(x => x.AccountId).WithMessage(TransactionMessages.SameAccount);
            RuleFor(x => x.CategoryId).Null().WithMessage("Переказ не має категорії");
            RuleFor(x => x.ToAmount!.Value).GreaterThan(0).WithMessage(TransactionMessages.AmountPositive)
                .Must(Money.IsValid).WithMessage("Сума може мати щонайбільше 2 знаки після коми")
                .When(x => x.ToAmount is not null);
        }).Otherwise(() =>
        {
            RuleFor(x => x.CategoryId).NotNull().WithMessage(TransactionMessages.CategoryRequired);
            RuleFor(x => x.ToAccountId).Null().WithMessage("Рахунок зарахування можливий лише для переказу");
            RuleFor(x => x.ToAmount).Null().WithMessage("Сума зарахування можлива лише для переказу");
        });
    }
}

/// <summary>
/// The request together with the rows it references, loaded by the service (null = not found or another user's).
/// <paramref name="Existing"/> is set when editing, so an archived account or category already on the row stays allowed.
/// </summary>
public sealed record TransactionReferences(
    SaveTransactionRequest Request,
    Account? Account,
    Account? ToAccount,
    Category? Category,
    Transaction? Existing = null);

/// <summary>Rules that depend on the referenced accounts and category. Pure: the caller loads the data.</summary>
public sealed class TransactionReferencesValidator : AbstractValidator<TransactionReferences>
{
    public TransactionReferencesValidator()
    {
        RuleFor(x => x.Account).NotNull().OverridePropertyName("accountId").WithMessage(TransactionMessages.AccountNotFound);
        RuleFor(x => x.Account).Must((x, a) => !a!.IsArchived || x.Existing?.AccountId == a.Id)
            .When(x => x.Account is not null).OverridePropertyName("accountId").WithMessage(TransactionMessages.ArchivedAccount);

        When(x => x.Request.Type == TransactionType.Transfer, () =>
        {
            RuleFor(x => x.ToAccount).NotNull().OverridePropertyName("toAccountId").WithMessage(TransactionMessages.AccountNotFound);
            RuleFor(x => x.ToAccount).Must((x, a) => !a!.IsArchived || x.Existing?.ToAccountId == a.Id)
                .When(x => x.ToAccount is not null).OverridePropertyName("toAccountId").WithMessage(TransactionMessages.ArchivedAccount);
            RuleFor(x => x.Request.ToAmount).NotNull()
                .When(x => x.Account is not null && x.ToAccount is not null && x.Account.Currency != x.ToAccount.Currency)
                .OverridePropertyName("toAmount").WithMessage(TransactionMessages.ToAmountRequired);
            RuleFor(x => x.Request.ToAmount).Must((x, toAmount) => toAmount is null || toAmount == x.Request.Amount)
                .When(x => x.Account is not null && x.ToAccount is not null && x.Account.Currency == x.ToAccount.Currency)
                .OverridePropertyName("toAmount").WithMessage(TransactionMessages.ToAmountMustMatch);
        }).Otherwise(() =>
        {
            RuleFor(x => x.Category).NotNull().OverridePropertyName("categoryId").WithMessage(TransactionMessages.CategoryNotFound);
            RuleFor(x => x.Category).Must((x, c) => IsMatchingType(x.Request.Type, c!.Type))
                .When(x => x.Category is not null).OverridePropertyName("categoryId").WithMessage(TransactionMessages.CategoryTypeMismatch);
            RuleFor(x => x.Category).Must((x, c) => !c!.IsArchived || x.Existing?.CategoryId == c.Id)
                .When(x => x.Category is not null).OverridePropertyName("categoryId").WithMessage(TransactionMessages.ArchivedCategory);
        });
    }

    private static bool IsMatchingType(TransactionType transaction, CategoryType category) =>
        (transaction, category) is (TransactionType.Income, CategoryType.Income) or (TransactionType.Expense, CategoryType.Expense);
}
