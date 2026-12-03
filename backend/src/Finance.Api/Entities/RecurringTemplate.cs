namespace Finance.Api.Entities;

public enum RecurrenceFrequency
{
    Weekly,
    Monthly,
}

/// <summary>A repeating income or expense. The background job books it on every occurrence up to today.</summary>
public class RecurringTemplate : IUserOwned
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public TransactionType Type { get; set; }
    public Guid AccountId { get; set; }
    public Account Account { get; set; } = null!;
    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public decimal Amount { get; set; }
    public string? Description { get; set; }
    public RecurrenceFrequency Frequency { get; set; }
    /// <summary>First occurrence; for monthly templates its day of month is the anchor (31 → last day in short months).</summary>
    public DateOnly StartDate { get; set; }
    public DateOnly NextRunDate { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
}
