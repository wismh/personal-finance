using Finance.Api.Auth;
using Finance.Api.Common;
using Finance.Api.Data;
using Finance.Api.DTOs;
using Finance.Api.Entities;
using Finance.Api.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Finance.Api.Services;

public sealed class AccountService(AppDbContext db, AccountBalanceRepository balances, ICurrentUser currentUser, TimeProvider time)
{
    public async Task<IReadOnlyList<AccountDto>> ListAsync(CancellationToken ct)
    {
        var accounts = await db.Accounts.AsNoTracking().OrderBy(a => a.IsArchived).ThenBy(a => a.CreatedAt).ToListAsync(ct);
        var rows = await balances.GetAllAsync(currentUser.UserId, ct);
        return accounts.Select(a => ToDto(a, rows.GetValueOrDefault(a.Id))).ToList();
    }

    public async Task<AccountDto> GetAsync(Guid id, CancellationToken ct)
    {
        var account = await FindAsync(id, ct);
        var rows = await balances.GetAllAsync(currentUser.UserId, ct);
        return ToDto(account, rows.GetValueOrDefault(id));
    }

    public async Task<AccountDto> CreateAsync(CreateAccountRequest request, CancellationToken ct)
    {
        var account = new Account
        {
            Id = Guid.CreateVersion7(),
            UserId = currentUser.UserId,
            Name = request.Name.Trim(),
            Type = request.Type,
            Currency = request.Currency,
            InitialBalance = request.InitialBalance,
            CreatedAt = time.GetUtcNow(),
        };
        db.Accounts.Add(account);
        await db.SaveChangesAsync(ct);
        return ToDto(account, null);
    }

    public async Task<AccountDto> UpdateAsync(Guid id, UpdateAccountRequest request, CancellationToken ct)
    {
        var account = await FindAsync(id, ct);
        if (account.Currency != request.Currency && await HasTransactionsAsync(id, ct))
            throw new BusinessValidationException("currency", "Валюту не можна змінити після першої операції");

        account.Name = request.Name.Trim();
        account.Type = request.Type;
        account.Currency = request.Currency;
        account.InitialBalance = request.InitialBalance;
        account.IsArchived = request.IsArchived;
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var account = await FindAsync(id, ct);
        if (await HasTransactionsAsync(id, ct))
            throw new ConflictException("Рахунок має операції. Заархівуйте його, щоб зберегти історію.");
        if (await db.RecurringTemplates.AnyAsync(r => r.AccountId == id, ct))
            throw new ConflictException("Рахунок використовується в регулярних платежах. Спершу видаліть їх або заархівуйте рахунок.");
        db.Accounts.Remove(account);
        await db.SaveChangesAsync(ct);
    }

    private Task<bool> HasTransactionsAsync(Guid accountId, CancellationToken ct) =>
        db.Transactions.AnyAsync(t => t.AccountId == accountId || t.ToAccountId == accountId, ct);

    private async Task<Account> FindAsync(Guid id, CancellationToken ct) =>
        await db.Accounts.SingleOrDefaultAsync(a => a.Id == id, ct) ?? throw new NotFoundException("Рахунок не знайдено");

    private static AccountDto ToDto(Account a, AccountBalanceRow? row) => new(
        a.Id, a.Name, a.Type, a.Currency, a.InitialBalance, row?.Balance ?? a.InitialBalance, a.IsArchived, row?.HasTransactions ?? false);
}
