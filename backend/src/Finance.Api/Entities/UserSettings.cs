namespace Finance.Api.Entities;

public class UserSettings
{
    public Guid UserId { get; set; }
    public string BaseCurrency { get; set; } = "UAH";
    public string TimeZone { get; set; } = "Europe/Kyiv";
    public string DateFormat { get; set; } = "dd.MM.yyyy";
    public string Theme { get; set; } = "light";
}
