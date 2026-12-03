using Finance.Api.Domain;

namespace Finance.Api.DTOs;

public sealed record BudgetDto(
    Guid Id,
    Guid CategoryId,
    string CategoryName,
    string CategoryIcon,
    string CategoryColor,
    decimal Limit,
    decimal Spent,
    decimal Remaining,
    decimal Percent,
    BudgetStatus Status);

public sealed record BudgetsResponse(string Month, string Currency, IReadOnlyList<BudgetDto> Items);

public sealed record CreateBudgetRequest(Guid CategoryId, decimal Amount);

public sealed record UpdateBudgetRequest(decimal Amount);

public sealed record ExchangeRateDto(string Currency, decimal Rate, DateOnly Date, string Source);

public sealed record DashboardAccountDto(Guid Id, string Name, string Currency, decimal Balance, decimal? BalanceInBase, bool IsArchived);

public sealed record DashboardDto(
    string Month,
    string BaseCurrency,
    decimal TotalBalance,
    DateOnly RatesDate,
    bool MissingRates,
    decimal Income,
    decimal Expense,
    decimal Net,
    IReadOnlyList<DashboardAccountDto> Accounts);
