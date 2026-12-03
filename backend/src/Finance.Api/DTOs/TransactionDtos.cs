using Finance.Api.Entities;

namespace Finance.Api.DTOs;

public sealed record TransactionDto(
    Guid Id,
    TransactionType Type,
    DateOnly Date,
    decimal Amount,
    decimal? ToAmount,
    Guid AccountId,
    string AccountName,
    string Currency,
    Guid? ToAccountId,
    string? ToAccountName,
    string? ToCurrency,
    Guid? CategoryId,
    string? CategoryName,
    string? CategoryIcon,
    string? CategoryColor,
    string? Description,
    bool IsRecurring,
    DateTimeOffset CreatedAt);

public sealed record SaveTransactionRequest(
    TransactionType Type,
    Guid AccountId,
    Guid? ToAccountId,
    Guid? CategoryId,
    decimal Amount,
    decimal? ToAmount,
    DateOnly Date,
    string? Description);

public sealed record SaveTransactionResponse(TransactionDto Transaction, IReadOnlyList<string> Warnings);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public enum TransactionSort
{
    Date,
    Amount,
}

/// <summary>Filters shared by the transaction list and the CSV export.</summary>
public class TransactionFilter
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public TransactionType? Type { get; set; }
    public Guid? AccountId { get; set; }
    public Guid? CategoryId { get; set; }
    public string? Search { get; set; }
    public TransactionSort Sort { get; set; } = TransactionSort.Date;
    public bool Desc { get; set; } = true;
}

public sealed class TransactionQuery : TransactionFilter
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
