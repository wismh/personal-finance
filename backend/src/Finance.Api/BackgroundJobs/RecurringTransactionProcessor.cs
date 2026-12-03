using Dapper;
using Finance.Api.Common;
using Finance.Api.Data;
using Finance.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Finance.Api.BackgroundJobs;

/// <summary>
/// Books due occurrences of recurring templates. Idempotent: each occurrence is inserted with
/// ON CONFLICT on (recurring_template_id, occurrence_date), so re-runs and restarts never duplicate rows.
/// </summary>
public sealed class RecurringTransactionProcessor(AppDbContext db, TimeProvider time, ILogger<RecurringTransactionProcessor> logger)
{
    private sealed record DueTemplate(
        Guid Id, Guid UserId, string Type, Guid AccountId, Guid CategoryId, decimal Amount, string? Description,
        string Frequency, DateOnly StartDate, DateOnly NextRunDate, string TimeZone);

    /// <summary>Processes every user's due templates, or only <paramref name="userId"/>'s. Returns the number of operations created.</summary>
    public async Task<int> ProcessDueAsync(Guid? userId, CancellationToken ct)
    {
        // Background work has no current user: this query filters by user explicitly and skips templates whose
        // account or category is archived (archived ones cannot receive new operations).
        const string sql = """
            SELECT r.id, r.user_id AS userid, r.type, r.account_id AS accountid, r.category_id AS categoryid, r.amount, r.description,
                   r.frequency, r.start_date AS startdate, r.next_run_date AS nextrundate, s.time_zone AS timezone
            FROM recurring_templates r
            JOIN user_settings s ON s.user_id = r.user_id
            JOIN accounts a ON a.id = r.account_id AND a.user_id = r.user_id AND NOT a.is_archived
            JOIN categories c ON c.id = r.category_id AND c.user_id = r.user_id AND NOT c.is_archived
            WHERE r.is_active AND r.next_run_date <= @Horizon AND (@UserId::uuid IS NULL OR r.user_id = @UserId)
            """;
        // The latest "today" on Earth is UTC+14: templates due after that cannot be due for anyone yet.
        var horizon = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime.AddHours(14));
        var templates = await db.Database.GetDbConnection().QueryAsync<DueTemplate>(
            new CommandDefinition(sql, new { Horizon = horizon, UserId = userId }, cancellationToken: ct));

        var created = 0;
        foreach (var template in templates)
        {
            var today = TimeZones.Today(time, template.TimeZone);
            var due = RecurrenceCalculator.Due(template.StartDate, Enum.Parse<Entities.RecurrenceFrequency>(template.Frequency), template.NextRunDate, today);
            if (due.Dates.Count == 0)
                continue;
            created += await BookAsync(template, due, ct);
        }

        if (created > 0)
            logger.LogInformation("Recurring job created {Count} operation(s)", created);
        return created;
    }

    private async Task<int> BookAsync(DueTemplate template, DueOccurrences due, CancellationToken ct)
    {
        const string insert = """
            INSERT INTO transactions (id, user_id, type, account_id, category_id, amount, date, description, created_at,
                                      recurring_template_id, occurrence_date)
            VALUES (@Id, @UserId, @Type, @AccountId, @CategoryId, @Amount, @Date, @Description, @CreatedAt, @TemplateId, @Date)
            ON CONFLICT (recurring_template_id, occurrence_date) DO NOTHING
            """;
        const string advance = """
            UPDATE recurring_templates SET next_run_date = @Next
            WHERE id = @Id AND user_id = @UserId AND next_run_date = @Previous
            """;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var connection = db.Database.GetDbConnection();
        var dbTx = tx.GetDbTransaction();
        var now = time.GetUtcNow();
        var created = 0;
        foreach (var date in due.Dates)
        {
            created += await connection.ExecuteAsync(new CommandDefinition(insert, new
            {
                Id = Guid.CreateVersion7(),
                template.UserId,
                template.Type,
                template.AccountId,
                template.CategoryId,
                template.Amount,
                Date = date,
                template.Description,
                CreatedAt = now,
                TemplateId = template.Id,
            }, dbTx, cancellationToken: ct));
        }
        await connection.ExecuteAsync(new CommandDefinition(advance,
            new { Next = due.NextRunDate, template.Id, template.UserId, Previous = template.NextRunDate }, dbTx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return created;
    }
}
