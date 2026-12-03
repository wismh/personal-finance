namespace Finance.Api.Entities;

public enum TransactionType
{
    Expense,
    Income,
    Transfer,
}

/// <summary>
/// One money movement. A transfer is a single row: <see cref="AccountId"/> is the source,
/// <see cref="ToAccountId"/> the destination and <see cref="ToAmount"/> the amount received in its currency.
/// </summary>
public class Transaction : IUserOwned
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public TransactionType Type { get; set; }
    public Guid AccountId { get; set; }
    public Account Account { get; set; } = null!;
    public Guid? ToAccountId { get; set; }
    public Account? ToAccount { get; set; }
    public Guid? CategoryId { get; set; }
    public Category? Category { get; set; }
    public decimal Amount { get; set; }
    public decimal? ToAmount { get; set; }
    public DateOnly Date { get; set; }
    public string? Description { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
