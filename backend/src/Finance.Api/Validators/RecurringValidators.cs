using Finance.Api.Common;
using Finance.Api.DTOs;
using Finance.Api.Entities;
using FluentValidation;

namespace Finance.Api.Validators;

public sealed class CreateRecurringRequestValidator : AbstractValidator<CreateRecurringRequest>
{
    public CreateRecurringRequestValidator()
    {
        RuleFor(x => x.Type).Must(t => t is TransactionType.Income or TransactionType.Expense)
            .WithMessage("Регулярною може бути лише витрата або дохід");
        RuleFor(x => x.AccountId).NotEmpty().WithMessage("Оберіть рахунок");
        RuleFor(x => x.CategoryId).NotEmpty().WithMessage("Оберіть категорію");
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage(TransactionMessages.AmountPositive).Must(Money.IsValid).WithMessage("Некоректна сума");
        RuleFor(x => x.Frequency).IsInEnum().WithMessage("Невідома періодичність");
        RuleFor(x => x.StartDate).NotEqual(default(DateOnly)).WithMessage("Вкажіть дату першого платежу");
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

public sealed class UpdateRecurringRequestValidator : AbstractValidator<UpdateRecurringRequest>
{
    public UpdateRecurringRequestValidator()
    {
        RuleFor(x => x.AccountId).NotEmpty().WithMessage("Оберіть рахунок");
        RuleFor(x => x.CategoryId).NotEmpty().WithMessage("Оберіть категорію");
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage(TransactionMessages.AmountPositive).Must(Money.IsValid).WithMessage("Некоректна сума");
        RuleFor(x => x.Description).MaximumLength(500);
    }
}
