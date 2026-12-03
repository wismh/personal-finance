using Finance.Api.Auth;
using Finance.Api.Common;
using Finance.Api.Data;
using Finance.Api.Domain;
using Finance.Api.DTOs;
using Finance.Api.Entities;
using Finance.Api.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Finance.Api.Services;

public sealed class BudgetService(
    AppDbContext db,
    BudgetRepository repository,
    UserContextService userContext,
    ICurrentUser currentUser,
    TimeProvider time)
{
    public async Task<BudgetsResponse> ListAsync(string? month, CancellationToken ct)
    {
        var (year, m) = await userContext.ResolveMonthAsync(month, ct);
        var (from, to) = BudgetProgress.MonthRange(year, m);
        var settings = await userContext.SettingsAsync(ct);
        var rows = await repository.GetWithSpendingAsync(currentUser.UserId, settings.BaseCurrency, from, to, ct);

        var items = rows.Select(r =>
        {
            var progress = BudgetProgress.Calculate(r.Limit, r.Spent);
            return new BudgetDto(r.Id, r.CategoryId, r.CategoryName, r.CategoryIcon, r.CategoryColor, r.Limit, r.Spent,
                progress.Remaining, progress.Percent, progress.Status);
        }).ToList();
        return new BudgetsResponse($"{year:D4}-{m:D2}", settings.BaseCurrency, items);
    }

    public async Task<Guid> CreateAsync(CreateBudgetRequest request, CancellationToken ct)
    {
        var category = await db.Categories.AsNoTracking().SingleOrDefaultAsync(c => c.Id == request.CategoryId, ct)
            ?? throw new BusinessValidationException("categoryId", "Категорію не знайдено");
        if (category.Type != CategoryType.Expense)
            throw new BusinessValidationException("categoryId", "Бюджет можна задати лише для категорії витрат");
        if (category.IsArchived)
            throw new BusinessValidationException("categoryId", "Категорія в архіві");
        if (await db.Budgets.AnyAsync(b => b.CategoryId == request.CategoryId && b.ClosedAt == null, ct))
            throw new ConflictException("Для цієї категорії бюджет уже є");

        var budget = new Budget
        {
            Id = Guid.CreateVersion7(),
            UserId = currentUser.UserId,
            CategoryId = request.CategoryId,
            Amount = request.Amount,
            CreatedAt = time.GetUtcNow(),
        };
        db.Budgets.Add(budget);
        await db.SaveChangesAsync(ct);
        return budget.Id;
    }

    public async Task UpdateAsync(Guid id, UpdateBudgetRequest request, CancellationToken ct)
    {
        var budget = await FindAsync(id, ct);
        budget.Amount = request.Amount;
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        db.Budgets.Remove(await FindAsync(id, ct));
        await db.SaveChangesAsync(ct);
    }

    private async Task<Budget> FindAsync(Guid id, CancellationToken ct) =>
        await db.Budgets.SingleOrDefaultAsync(b => b.Id == id && b.ClosedAt == null, ct)
        ?? throw new NotFoundException("Бюджет не знайдено");
}
