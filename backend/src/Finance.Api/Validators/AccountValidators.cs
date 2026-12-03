using Finance.Api.Common;
using Finance.Api.DTOs;
using FluentValidation;

namespace Finance.Api.Validators;

public sealed class CreateAccountRequestValidator : AbstractValidator<CreateAccountRequest>
{
    public CreateAccountRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Вкажіть назву рахунку").MaximumLength(100);
        RuleFor(x => x.Type).IsInEnum().WithMessage("Невідомий тип рахунку");
        RuleFor(x => x.Currency).Must(Currencies.IsAccountCurrency).WithMessage("Непідтримувана валюта");
        RuleFor(x => x.InitialBalance).Must(Money.IsValid).WithMessage("Некоректна сума");
    }
}

public sealed class UpdateAccountRequestValidator : AbstractValidator<UpdateAccountRequest>
{
    public UpdateAccountRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Вкажіть назву рахунку").MaximumLength(100);
        RuleFor(x => x.Type).IsInEnum().WithMessage("Невідомий тип рахунку");
        RuleFor(x => x.Currency).Must(Currencies.IsAccountCurrency).WithMessage("Непідтримувана валюта");
        RuleFor(x => x.InitialBalance).Must(Money.IsValid).WithMessage("Некоректна сума");
    }
}

public sealed class CreateCategoryRequestValidator : AbstractValidator<CreateCategoryRequest>
{
    public CreateCategoryRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Вкажіть назву категорії").MaximumLength(60);
        RuleFor(x => x.Type).IsInEnum().WithMessage("Невідомий тип категорії");
        RuleFor(x => x.Icon).MaximumLength(16);
        RuleFor(x => x.Color!).Matches("^#[0-9A-Fa-f]{6}$").When(x => x.Color is not null).WithMessage("Колір у форматі #RRGGBB");
    }
}

public sealed class UpdateCategoryRequestValidator : AbstractValidator<UpdateCategoryRequest>
{
    public UpdateCategoryRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Вкажіть назву категорії").MaximumLength(60);
        RuleFor(x => x.Icon).MaximumLength(16);
        RuleFor(x => x.Color!).Matches("^#[0-9A-Fa-f]{6}$").When(x => x.Color is not null).WithMessage("Колір у форматі #RRGGBB");
    }
}
