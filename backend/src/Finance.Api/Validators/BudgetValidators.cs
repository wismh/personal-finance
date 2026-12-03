using Finance.Api.Common;
using Finance.Api.DTOs;
using FluentValidation;

namespace Finance.Api.Validators;

public sealed class CreateBudgetRequestValidator : AbstractValidator<CreateBudgetRequest>
{
    public CreateBudgetRequestValidator()
    {
        RuleFor(x => x.CategoryId).NotEmpty().WithMessage("Оберіть категорію");
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage("Ліміт має бути більшим за нуль").Must(Money.IsValid).WithMessage("Некоректна сума");
    }
}

public sealed class UpdateBudgetRequestValidator : AbstractValidator<UpdateBudgetRequest>
{
    public UpdateBudgetRequestValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage("Ліміт має бути більшим за нуль").Must(Money.IsValid).WithMessage("Некоректна сума");
    }
}
