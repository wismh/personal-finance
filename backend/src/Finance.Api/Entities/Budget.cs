namespace Finance.Api.Entities;

/// <summary>Monthly spending limit for one expense category, in the user's base currency.</summary>
public class Budget : IUserOwned
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public decimal Amount { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    /// <summary>Set when the category is archived; closed budgets are no longer tracked.</summary>
    public DateTimeOffset? ClosedAt { get; set; }
}
