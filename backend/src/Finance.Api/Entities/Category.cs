namespace Finance.Api.Entities;

public enum CategoryType
{
    Income,
    Expense,
}

public class Category : IUserOwned
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public required string Name { get; set; }
    public CategoryType Type { get; set; }
    public string Icon { get; set; } = "";
    public string Color { get; set; } = "#64748B";
    public bool IsArchived { get; set; }
}
