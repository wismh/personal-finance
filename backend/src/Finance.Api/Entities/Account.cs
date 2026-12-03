namespace Finance.Api.Entities;

public enum AccountType
{
    Cash,
    DebitCard,
    CreditCard,
    Savings,
}

public class Account : IUserOwned
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public required string Name { get; set; }
    public AccountType Type { get; set; }
    public required string Currency { get; set; }
    public decimal InitialBalance { get; set; }
    public bool IsArchived { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
