using Finance.Api.DTOs;
using Finance.Api.Validators;

namespace Finance.UnitTests.Auth;

public sealed class AuthValidatorTests
{
    private readonly RegisterRequestValidator _validator = new();

    [Theory]
    [InlineData("short1")]
    [InlineData("onlyletters")]
    [InlineData("12345678")]
    public void Weak_passwords_are_rejected(string password)
    {
        var result = _validator.Validate(new RegisterRequest("a@example.com", password, null, null));

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterRequest.Password));
    }

    [Fact]
    public void Valid_registration_passes_and_unknown_currency_fails()
    {
        Assert.True(_validator.Validate(new RegisterRequest("a@example.com", "Passw0rd", "EUR", "Europe/Kyiv")).IsValid);
        Assert.False(_validator.Validate(new RegisterRequest("a@example.com", "Passw0rd", "BTC", null)).IsValid);
        Assert.False(_validator.Validate(new RegisterRequest("not-an-email", "Passw0rd", null, null)).IsValid);
    }
}
