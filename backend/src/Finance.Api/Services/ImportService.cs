using System.Text;
using Finance.Api.Auth;
using Finance.Api.Common;
using Finance.Api.Data;
using Finance.Api.Domain.Csv;
using Finance.Api.DTOs;
using Finance.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Api.Services;

/// <summary>
/// Two-step CSV import. Preview parses the file and flags errors and likely duplicates without saving anything;
/// commit receives the rows the user confirmed, re-validates them and inserts them in one database transaction.
/// </summary>
public sealed class ImportService(AppDbContext db, ICurrentUser currentUser, TimeProvider time)
{
    public const long MaxFileBytes = 5 * 1024 * 1024;
    public const int MaxRows = 10_000;

    static ImportService() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public async Task<ImportPreviewDto> PreviewAsync(ImportPreviewForm form, CancellationToken ct)
    {
        if (form.File is null || form.File.Length == 0)
            throw new BusinessValidationException("file", "Оберіть CSV-файл");
        if (form.File.Length > MaxFileBytes)
            throw new BusinessValidationException("file", "Файл більший за 5 МБ");
        await ActiveAccountAsync(form.AccountId, ct);

        var table = CsvReader.Read(await ReadTextAsync(form.File, ct));
        if (table.Rows.Count == 0)
            throw new BusinessValidationException("file", "Файл порожній");
        var header = table.Rows[0];
        var dataRows = table.Rows.Skip(1).ToList();
        if (dataRows.Count > MaxRows)
            throw new BusinessValidationException("file", $"У файлі більше {MaxRows:N0} рядків. Розбийте його на частини.");

        var detected = CsvColumnMapping.Detect(header);
        var mapping = new CsvColumnMapping(
            Column(form.DateColumn, detected.Date),
            Column(form.AmountColumn, detected.Amount),
            Column(form.DescriptionColumn, detected.Description),
            Column(form.CategoryColumn, detected.Category),
            Column(form.TypeColumn, detected.Type));
        var delimiter = table.Delimiter == '\t' ? "tab" : table.Delimiter.ToString();
        if (!mapping.IsComplete)
            return new ImportPreviewDto(header, delimiter, mapping, false, dataRows.Count, 0, 0, []);

        var categories = await db.Categories.AsNoTracking().Where(c => !c.IsArchived)
            .Select(c => new CsvCategory(c.Id, c.Name, c.Type)).ToListAsync(ct);
        var defaults = new CsvDefaults(
            categories.FirstOrDefault(c => c.Id == form.DefaultExpenseCategoryId && c.Type == CategoryType.Expense)?.Id,
            categories.FirstOrDefault(c => c.Id == form.DefaultIncomeCategoryId && c.Type == CategoryType.Income)?.Id);
        var rows = CsvTransactionParser.Parse(dataRows, mapping, categories, defaults);
        var duplicates = CsvDuplicateDetector.Find(rows, await ExistingKeysAsync(form.AccountId, rows, ct));

        var dtos = rows.Select(r => new ImportPreviewRowDto(r.RowNumber, r.Date, r.Type, r.Amount, r.Description, r.CategoryId, r.Errors,
            duplicates.Contains(r.RowNumber))).ToList();
        return new ImportPreviewDto(header, delimiter, mapping, true, rows.Count, rows.Count(r => r.IsValid), duplicates.Count, dtos);
    }

    public async Task<ImportCommitResult> CommitAsync(ImportCommitRequest request, CancellationToken ct)
    {
        if (request.Rows.Count == 0)
            throw new BusinessValidationException("rows", "Немає рядків для імпорту");
        if (request.Rows.Count > MaxRows)
            throw new BusinessValidationException("rows", $"Не більше {MaxRows:N0} рядків за раз");
        await ActiveAccountAsync(request.AccountId, ct);
        var categories = await db.Categories.AsNoTracking().Where(c => !c.IsArchived).ToDictionaryAsync(c => c.Id, ct);

        var errors = new List<string>();
        foreach (var row in request.Rows)
        {
            var problem = row switch
            {
                { Type: not (TransactionType.Income or TransactionType.Expense) } => "можна імпортувати лише доходи та витрати",
                { Amount: <= 0 } => "сума має бути більшою за нуль",
                _ when !Money.IsValid(row.Amount) => "некоректна сума",
                _ when row.Date == default => "немає дати",
                _ when row.Description is { Length: > 500 } => "опис довший за 500 символів",
                _ when !categories.TryGetValue(row.CategoryId, out var c) => "категорію не знайдено",
                _ when categories[row.CategoryId].Type != (row.Type == TransactionType.Income ? CategoryType.Income : CategoryType.Expense)
                    => "тип категорії не відповідає типу операції",
                _ => null,
            };
            if (problem is not null)
                errors.Add($"Рядок {row.RowNumber}: {problem}");
        }
        if (errors.Count > 0)
            throw new BusinessValidationException(new Dictionary<string, string[]> { ["rows"] = errors.Take(20).ToArray() });

        var now = time.GetUtcNow();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        db.Transactions.AddRange(request.Rows.Select(r => new Transaction
        {
            Id = Guid.CreateVersion7(),
            UserId = currentUser.UserId,
            Type = r.Type,
            AccountId = request.AccountId,
            CategoryId = r.CategoryId,
            Amount = r.Amount,
            Date = r.Date,
            Description = string.IsNullOrWhiteSpace(r.Description) ? null : r.Description.Trim(),
            CreatedAt = now,
        }));
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new ImportCommitResult(request.Rows.Count);
    }

    /// <summary>Requested column: omitted = detected from the header, negative or out of range = the file has no such column.</summary>
    private static int? Column(int? requested, int? detected) => requested switch
    {
        null => detected,
        < 0 => null,
        var index => index,
    };

    private async Task ActiveAccountAsync(Guid accountId, CancellationToken ct)
    {
        var account = await db.Accounts.AsNoTracking().SingleOrDefaultAsync(a => a.Id == accountId, ct)
            ?? throw new BusinessValidationException("accountId", "Рахунок не знайдено");
        if (account.IsArchived)
            throw new BusinessValidationException("accountId", "Не можна імпортувати в архівний рахунок");
    }

    private async Task<IEnumerable<DuplicateKey>> ExistingKeysAsync(Guid accountId, IReadOnlyList<ParsedCsvRow> rows, CancellationToken ct)
    {
        var dates = rows.Where(r => r.Date is not null).Select(r => r.Date!.Value).ToList();
        if (dates.Count == 0)
            return [];
        var (min, max) = (dates.Min(), dates.Max());
        var existing = await db.Transactions.AsNoTracking()
            .Where(t => t.AccountId == accountId && t.Type != TransactionType.Transfer && t.Date >= min && t.Date <= max)
            .Select(t => new { t.Date, t.Amount, t.Description })
            .ToListAsync(ct);
        return existing.Select(t => DuplicateKey.Of(t.Date, t.Amount, t.Description));
    }

    /// <summary>UTF-8 (with or without BOM); files that are not valid UTF-8 are read as Windows-1251, common in Ukrainian bank exports.</summary>
    private static async Task<string> ReadTextAsync(IFormFile file, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        var bytes = buffer.ToArray();
        try
        {
            return new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.GetEncoding(1251).GetString(bytes);
        }
    }
}
