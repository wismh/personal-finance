namespace Finance.Api.Entities;

public class User
{
    public Guid Id { get; set; }
    public required string Email { get; set; }
    public string PasswordHash { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }

    public UserSettings Settings { get; set; } = null!;
}
