using Finance.Api.Entities;

namespace Finance.Api.DTOs;

public sealed record CategoryDto(Guid Id, string Name, CategoryType Type, string Icon, string Color, bool IsArchived);

public sealed record CreateCategoryRequest(string Name, CategoryType Type, string? Icon, string? Color);

public sealed record UpdateCategoryRequest(string Name, string? Icon, string? Color, bool IsArchived);

public enum CategoryDeleteOutcome
{
    /// <summary>The category had no transactions and was removed.</summary>
    Deleted,
    /// <summary>The category had transactions and was archived.</summary>
    Archived,
    /// <summary>Transactions were moved to another category, then the category was removed.</summary>
    Moved,
}

public sealed record DeleteCategoryResult(CategoryDeleteOutcome Outcome, int MovedTransactions);
