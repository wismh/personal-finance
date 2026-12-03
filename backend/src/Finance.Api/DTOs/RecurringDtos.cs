using Finance.Api.Entities;

namespace Finance.Api.DTOs;

public sealed record RecurringTemplateDto(
    Guid Id,
    TransactionType Type,
    Guid AccountId,
    string AccountName,
    string Currency,
    Guid CategoryId,
    string CategoryName,
    string CategoryIcon,
    decimal Amount,
    string? Description,
    RecurrenceFrequency Frequency,
    DateOnly StartDate,
    DateOnly NextRunDate,
    bool IsActive);

public sealed record CreateRecurringRequest(
    TransactionType Type, Guid AccountId, Guid CategoryId, decimal Amount, string? Description, RecurrenceFrequency Frequency, DateOnly StartDate);

public sealed record UpdateRecurringRequest(Guid AccountId, Guid CategoryId, decimal Amount, string? Description, bool IsActive);

public sealed record RunRecurringResult(int Created);
