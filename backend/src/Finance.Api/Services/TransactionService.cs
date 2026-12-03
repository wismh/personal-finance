using Finance.Api.Auth;
using Finance.Api.Common;
using Finance.Api.Data;
using Finance.Api.DTOs;
using Finance.Api.Entities;
using Finance.Api.Repositories;
using Finance.Api.Validators;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Finance.Api.Services;

public sealed class TransactionService(
    AppDbContext db,
    AccountBalanceRepository balances,
    IValidator<TransactionReferences> referencesValidator,
    ICurrentUser currentUser,
    TimeProvider time)
{
    public const string NegativeBalanceWarning = "Баланс рахунку стане від'ємним";
    public const int MaxPageSize = 100;

    public async Task<PagedResult<TransactionDto>> ListAsync(TransactionQuery query, CancellationToken ct)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);
        var filtered = Filter(query);

        var total = await filtered.CountAsync(ct);
        var items = await Project(filtered).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<TransactionDto>(items, page, pageSize, total);
    }

    /// <summary>All rows matching the filter, for export.</summary>
    public async Task<IReadOnlyList<TransactionDto>> ListAllAsync(TransactionFilter filter, int limit, CancellationToken ct) =>
        await Project(Filter(filter)).Take(limit).ToListAsync(ct);

    public async Task<TransactionDto> GetAsync(Guid id, CancellationToken ct) =>
        await Project(db.Transactions.Where(t => t.Id == id)).SingleOrDefaultAsync(ct)
        ?? throw new NotFoundException("Операцію не знайдено");

    public async Task<SaveTransactionResponse> CreateAsync(SaveTransactionRequest request, CancellationToken ct)
    {
        var refs = await LoadReferencesAsync(request, null, ct);
        var transaction = new Transaction
        {
            Id = Guid.CreateVersion7(),
            UserId = currentUser.UserId,
            CreatedAt = time.GetUtcNow(),
        };
        Apply(transaction, refs);
        db.Transactions.Add(transaction);
        await db.SaveChangesAsync(ct);
        return new SaveTransactionResponse(await GetAsync(transaction.Id, ct), await WarningsAsync(refs, ct));
    }

    public async Task<SaveTransactionResponse> UpdateAsync(Guid id, SaveTransactionRequest request, CancellationToken ct)
    {
        var transaction = await db.Transactions.SingleOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new NotFoundException("Операцію не знайдено");
        var refs = await LoadReferencesAsync(request, transaction, ct);
        Apply(transaction, refs);
        await db.SaveChangesAsync(ct);
        return new SaveTransactionResponse(await GetAsync(id, ct), await WarningsAsync(refs, ct));
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var deleted = await db.Transactions.Where(t => t.Id == id).ExecuteDeleteAsync(ct);
        if (deleted == 0)
            throw new NotFoundException("Операцію не знайдено");
    }

    private async Task<TransactionReferences> LoadReferencesAsync(SaveTransactionRequest request, Transaction? existing, CancellationToken ct)
    {
        // Query filters scope these lookups to the current user: another user's id loads as null.
        var ids = new[] { request.AccountId, request.ToAccountId ?? Guid.Empty };
        var accounts = await db.Accounts.AsNoTracking().Where(a => ids.Contains(a.Id)).ToListAsync(ct);
        var category = request.CategoryId is { } categoryId
            ? await db.Categories.AsNoTracking().SingleOrDefaultAsync(c => c.Id == categoryId, ct)
            : null;

        var refs = new TransactionReferences(
            request,
            accounts.SingleOrDefault(a => a.Id == request.AccountId),
            request.ToAccountId is { } toId ? accounts.SingleOrDefault(a => a.Id == toId) : null,
            category,
            existing);
        (await referencesValidator.ValidateAsync(refs, ct)).ThrowIfInvalid();
        return refs;
    }

    private static void Apply(Transaction t, TransactionReferences refs)
    {
        var r = refs.Request;
        var isTransfer = r.Type == TransactionType.Transfer;
        t.Type = r.Type;
        t.AccountId = r.AccountId;
        t.ToAccountId = isTransfer ? r.ToAccountId : null;
        t.CategoryId = isTransfer ? null : r.CategoryId;
        t.Amount = r.Amount;
        // Same-currency transfers move the same amount; the client may omit ToAmount.
        t.ToAmount = isTransfer ? r.ToAmount ?? r.Amount : null;
        t.Date = r.Date;
        t.Description = string.IsNullOrWhiteSpace(r.Description) ? null : r.Description.Trim();
    }

    /// <summary>Money leaving a non-credit account may make it negative: allowed, but the user is warned.</summary>
    private async Task<IReadOnlyList<string>> WarningsAsync(TransactionReferences refs, CancellationToken ct)
    {
        var account = refs.Account!;
        if (refs.Request.Type == TransactionType.Income || account.Type == AccountType.CreditCard)
            return [];
        var balance = await balances.GetBalanceAsync(currentUser.UserId, account.Id, ct);
        return balance < 0 ? [NegativeBalanceWarning] : [];
    }

    private IQueryable<Transaction> Filter(TransactionFilter f)
    {
        var q = db.Transactions.AsNoTracking();
        if (f.From is { } from)
            q = q.Where(t => t.Date >= from);
        if (f.To is { } to)
            q = q.Where(t => t.Date <= to);
        if (f.Type is { } type)
            q = q.Where(t => t.Type == type);
        if (f.AccountId is { } accountId)
            q = q.Where(t => t.AccountId == accountId || t.ToAccountId == accountId);
        if (f.CategoryId is { } categoryId)
            q = q.Where(t => t.CategoryId == categoryId);
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var pattern = "%" + EscapeLike(f.Search.Trim()) + "%";
            q = q.Where(t => t.Description != null && EF.Functions.ILike(t.Description, pattern, "\\"));
        }

        return (f.Sort, f.Desc) switch
        {
            (TransactionSort.Amount, true) => q.OrderByDescending(t => t.Amount).ThenByDescending(t => t.Date).ThenByDescending(t => t.Id),
            (TransactionSort.Amount, false) => q.OrderBy(t => t.Amount).ThenBy(t => t.Date).ThenBy(t => t.Id),
            (_, false) => q.OrderBy(t => t.Date).ThenBy(t => t.CreatedAt).ThenBy(t => t.Id),
            _ => q.OrderByDescending(t => t.Date).ThenByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id),
        };
    }

    private static IQueryable<TransactionDto> Project(IQueryable<Transaction> q) => q.Select(t => new TransactionDto(
        t.Id,
        t.Type,
        t.Date,
        t.Amount,
        t.ToAmount,
        t.AccountId,
        t.Account.Name,
        t.Account.Currency,
        t.ToAccountId,
        t.ToAccount != null ? t.ToAccount.Name : null,
        t.ToAccount != null ? t.ToAccount.Currency : null,
        t.CategoryId,
        t.Category != null ? t.Category.Name : null,
        t.Category != null ? t.Category.Icon : null,
        t.Category != null ? t.Category.Color : null,
        t.Description,
        t.RecurringTemplateId != null,
        t.CreatedAt));

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
