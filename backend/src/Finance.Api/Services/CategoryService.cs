using Finance.Api.Auth;
using Finance.Api.Common;
using Finance.Api.Data;
using Finance.Api.DTOs;
using Finance.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Api.Services;

public sealed class CategoryService(AppDbContext db, ICurrentUser currentUser, TimeProvider time)
{
    public async Task<IReadOnlyList<CategoryDto>> ListAsync(bool includeArchived, CancellationToken ct) =>
        await db.Categories.AsNoTracking()
            .Where(c => includeArchived || !c.IsArchived)
            .OrderBy(c => c.Type).ThenBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Type, c.Icon, c.Color, c.IsArchived))
            .ToListAsync(ct);

    public async Task<CategoryDto> CreateAsync(CreateCategoryRequest request, CancellationToken ct)
    {
        var category = new Category
        {
            Id = Guid.CreateVersion7(),
            UserId = currentUser.UserId,
            Name = request.Name.Trim(),
            Type = request.Type,
            Icon = request.Icon ?? "",
            Color = request.Color ?? "#64748B",
        };
        db.Categories.Add(category);
        await db.SaveChangesAsync(ct);
        return ToDto(category);
    }

    public async Task<CategoryDto> UpdateAsync(Guid id, UpdateCategoryRequest request, CancellationToken ct)
    {
        var category = await FindAsync(id, ct);
        category.Name = request.Name.Trim();
        category.Icon = request.Icon ?? category.Icon;
        category.Color = request.Color ?? category.Color;
        if (request.IsArchived && !category.IsArchived)
            await OnArchivingAsync(category, ct);
        category.IsArchived = request.IsArchived;
        await db.SaveChangesAsync(ct);
        return ToDto(category);
    }

    /// <summary>
    /// No transactions: delete. Transactions and a target category: move them, then delete.
    /// Transactions and no target: archive, so history and analytics keep the category.
    /// </summary>
    public async Task<DeleteCategoryResult> DeleteAsync(Guid id, Guid? moveTo, CancellationToken ct)
    {
        var category = await FindAsync(id, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var moved = 0;
        if (moveTo is { } targetId)
        {
            if (targetId == id)
                throw new BusinessValidationException("moveTo", "Оберіть іншу категорію");
            var target = await db.Categories.SingleOrDefaultAsync(c => c.Id == targetId, ct)
                ?? throw new BusinessValidationException("moveTo", "Категорію для перенесення не знайдено");
            if (target.Type != category.Type)
                throw new BusinessValidationException("moveTo", "Категорія для перенесення має бути того ж типу");
            if (target.IsArchived)
                throw new BusinessValidationException("moveTo", "Не можна переносити операції в архівну категорію");

            moved = await db.Transactions.Where(t => t.CategoryId == id)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.CategoryId, targetId), ct);
            await MoveDependentsAsync(id, targetId, ct);
        }

        var outcome = moveTo is not null ? CategoryDeleteOutcome.Moved : CategoryDeleteOutcome.Deleted;
        if (moveTo is null && (await db.Transactions.AnyAsync(t => t.CategoryId == id, ct) || await HasDependentsAsync(id, ct)))
        {
            await OnArchivingAsync(category, ct);
            category.IsArchived = true;
            outcome = CategoryDeleteOutcome.Archived;
        }
        else
        {
            await RemoveDependentsAsync(id, ct);
            db.Categories.Remove(category);
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new DeleteCategoryResult(outcome, moved);
    }

    /// <summary>An archived category is no longer tracked: its open budget is closed.</summary>
    private Task OnArchivingAsync(Category category, CancellationToken ct) =>
        db.Budgets.Where(b => b.CategoryId == category.Id && b.ClosedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(b => b.ClosedAt, time.GetUtcNow()), ct);

    /// <summary>Recurring templates follow their category's operations to the target category.</summary>
    private Task MoveDependentsAsync(Guid fromId, Guid toId, CancellationToken ct) =>
        db.RecurringTemplates.Where(r => r.CategoryId == fromId).ExecuteUpdateAsync(s => s.SetProperty(r => r.CategoryId, toId), ct);

    /// <summary>A category used by a recurring template is archived rather than deleted, like one with operations.</summary>
    private Task<bool> HasDependentsAsync(Guid id, CancellationToken ct) => db.RecurringTemplates.AnyAsync(r => r.CategoryId == id, ct);

    private static Task RemoveDependentsAsync(Guid id, CancellationToken ct) => Task.CompletedTask;

    private async Task<Category> FindAsync(Guid id, CancellationToken ct) =>
        await db.Categories.SingleOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundException("Категорію не знайдено");

    private static CategoryDto ToDto(Category c) => new(c.Id, c.Name, c.Type, c.Icon, c.Color, c.IsArchived);
}
