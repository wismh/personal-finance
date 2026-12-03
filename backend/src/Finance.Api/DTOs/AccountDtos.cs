using Finance.Api.Entities;

namespace Finance.Api.DTOs;

public sealed record AccountDto(
    Guid Id,
    string Name,
    AccountType Type,
    string Currency,
    decimal InitialBalance,
    decimal Balance,
    bool IsArchived,
    bool HasTransactions);

public sealed record CreateAccountRequest(string Name, AccountType Type, string Currency, decimal InitialBalance);

public sealed record UpdateAccountRequest(string Name, AccountType Type, string Currency, decimal InitialBalance, bool IsArchived);
