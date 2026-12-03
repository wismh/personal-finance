using Finance.Api.Auth;
using Finance.Api.BackgroundJobs;
using Finance.Api.Common;
using Finance.Api.Data;
using Finance.Api.Domain;
using Finance.Api.DTOs;
using Finance.Api.Entities;
using Finance.Api.Validators;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Finance.Api.Services;

public sealed class RecurringService(
    AppDbContext db,
    RecurringTransactionProcessor processor,
    IValidator<TransactionReferences> referencesValidator,
    UserContextService userContext,
    ICurrentUser currentUser,
    TimeProvider time)
{
    public async Task<IReadOnlyList<RecurringTemplateDto>> ListAsync(CancellationToken ct) =>
        await db.RecurringTemplates.AsNoTracking()
            .OrderByDescending(r => r.IsActive).ThenBy(r => r.NextRunDate)
            .Select(r => new RecurringTemplateDto(r.Id, r.Type, r.AccountId, r.Account.Name, r.Account.Currency, r.CategoryId,
                r.Category.Name, r.Category.Icon, r.Amount, r.Description, r.Frequency, r.StartDate, r.NextRunDate, r.IsActive))
            .ToListAsync(ct);

    /// <summary>
    /// Creates a template. A start date in the past is not back-filled: the first booking is the first occurrence
    /// from today on. An occurrence due today is booked right away.
    /// </summary>
    public async Task<RecurringTemplateDto> CreateAsync(CreateRecurringRequest request, CancellationToken ct)
    {
        await ValidateReferencesAsync(request.Type, request.AccountId, request.CategoryId, request.Amount, null, ct);
        var today = await userContext.TodayAsync(ct);
        var template = new RecurringTemplate
        {
            Id = Guid.CreateVersion7(),
            UserId = currentUser.UserId,
            Type = request.Type,
            AccountId = request.AccountId,
            CategoryId = request.CategoryId,
            Amount = request.Amount,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Frequency = request.Frequency,
            StartDate = request.StartDate,
            NextRunDate = RecurrenceCalculator.FirstOnOrAfter(request.StartDate, request.Frequency, today),
            CreatedAt = time.GetUtcNow(),
        };
        db.RecurringTemplates.Add(template);
        await db.SaveChangesAsync(ct);
        await processor.ProcessDueAsync(currentUser.UserId, ct);
        return await GetAsync(template.Id, ct);
    }

    public async Task<RecurringTemplateDto> UpdateAsync(Guid id, UpdateRecurringRequest request, CancellationToken ct)
    {
        var template = await FindAsync(id, ct);
        await ValidateReferencesAsync(template.Type, request.AccountId, request.CategoryId, request.Amount, template, ct);

        // Re-activating a paused template does not book the occurrences missed while it was paused.
        if (request.IsActive && !template.IsActive)
            template.NextRunDate = RecurrenceCalculator.FirstOnOrAfter(template.StartDate, template.Frequency, await userContext.TodayAsync(ct));

        template.AccountId = request.AccountId;
        template.CategoryId = request.CategoryId;
        template.Amount = request.Amount;
        template.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        template.IsActive = request.IsActive;
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    /// <summary>Deletes the template; operations it already booked stay (unlinked).</summary>
    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        db.RecurringTemplates.Remove(await FindAsync(id, ct));
        await db.SaveChangesAsync(ct);
    }

    public async Task<RunRecurringResult> RunNowAsync(CancellationToken ct) =>
        new(await processor.ProcessDueAsync(currentUser.UserId, ct));

    private async Task<RecurringTemplateDto> GetAsync(Guid id, CancellationToken ct) =>
        (await ListAsync(ct)).SingleOrDefault(r => r.Id == id) ?? throw new NotFoundException("Шаблон не знайдено");

    private async Task<RecurringTemplate> FindAsync(Guid id, CancellationToken ct) =>
        await db.RecurringTemplates.SingleOrDefaultAsync(r => r.Id == id, ct) ?? throw new NotFoundException("Шаблон не знайдено");

    private async Task ValidateReferencesAsync(TransactionType type, Guid accountId, Guid categoryId, decimal amount, RecurringTemplate? existing, CancellationToken ct)
    {
        var account = await db.Accounts.AsNoTracking().SingleOrDefaultAsync(a => a.Id == accountId, ct);
        var category = await db.Categories.AsNoTracking().SingleOrDefaultAsync(c => c.Id == categoryId, ct);
        var request = new SaveTransactionRequest(type, accountId, null, categoryId, amount, null, DateOnly.MinValue, null);
        var existingRow = existing is null ? null : new Transaction { AccountId = existing.AccountId, CategoryId = existing.CategoryId };
        (await referencesValidator.ValidateAsync(new TransactionReferences(request, account, null, category, existingRow), ct)).ThrowIfInvalid();
    }
}
