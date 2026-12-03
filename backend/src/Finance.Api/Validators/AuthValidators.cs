using Finance.Api.Common;
using Finance.Api.DTOs;
using FluentValidation;

namespace Finance.Api.Validators;

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage("Вкажіть email")
            .EmailAddress().WithMessage("Некоректний email")
            .MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().WithMessage("Вкажіть пароль")
            .MinimumLength(8).WithMessage("Пароль має містити щонайменше 8 символів")
            .MaximumLength(128)
            .Matches("[A-Za-zА-Яа-яІіЇїЄєҐґ]").WithMessage("Пароль має містити літеру")
            .Matches("[0-9]").WithMessage("Пароль має містити цифру");
        RuleFor(x => x.BaseCurrency!).Must(Currencies.IsSupported).When(x => x.BaseCurrency is not null)
            .WithMessage("Непідтримувана валюта");
        RuleFor(x => x.TimeZone!).Must(TimeZones.IsValid).When(x => x.TimeZone is not null)
            .WithMessage("Невідомий часовий пояс");
    }
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage("Вкажіть email");
        RuleFor(x => x.Password).NotEmpty().WithMessage("Вкажіть пароль");
    }
}

public sealed class UpdateSettingsRequestValidator : AbstractValidator<UpdateSettingsRequest>
{
    public static readonly string[] DateFormats = ["dd.MM.yyyy", "yyyy-MM-dd", "MM/dd/yyyy"];

    public UpdateSettingsRequestValidator()
    {
        RuleFor(x => x.BaseCurrency).Must(Currencies.IsSupported).WithMessage("Непідтримувана валюта");
        RuleFor(x => x.TimeZone).Must(TimeZones.IsValid).WithMessage("Невідомий часовий пояс");
        RuleFor(x => x.DateFormat).Must(DateFormats.Contains).WithMessage("Непідтримуваний формат дати");
        RuleFor(x => x.Theme).Must(t => t is "light" or "dark").WithMessage("Тема має бути light або dark");
    }
}
