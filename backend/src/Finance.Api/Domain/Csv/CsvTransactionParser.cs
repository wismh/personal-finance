using Finance.Api.Common;
using Finance.Api.Entities;

namespace Finance.Api.Domain.Csv;

public sealed record CsvCategory(Guid Id, string Name, CategoryType Type);

/// <summary>Default categories for rows whose category column is missing or does not match a category.</summary>
public sealed record CsvDefaults(Guid? ExpenseCategoryId, Guid? IncomeCategoryId);

public sealed record ParsedCsvRow(
    int RowNumber,
    DateOnly? Date,
    TransactionType? Type,
    decimal? Amount,
    string? Description,
    Guid? CategoryId,
    IReadOnlyList<string> Errors)
{
    public bool IsValid => Errors.Count == 0;
}

/// <summary>
/// Turns CSV rows into importable operations. Pure: categories are passed in. The sign of the amount gives the type
/// (negative = expense) unless the file has a type column; transfers are not imported.
/// </summary>
public static class CsvTransactionParser
{
    public static IReadOnlyList<ParsedCsvRow> Parse(
        IReadOnlyList<string[]> dataRows, CsvColumnMapping mapping, IReadOnlyList<CsvCategory> categories, CsvDefaults defaults, int firstRowNumber = 2)
    {
        var byName = categories.ToLookup(c => c.Name.Trim().ToLowerInvariant());
        var result = new List<ParsedCsvRow>(dataRows.Count);
        for (var i = 0; i < dataRows.Count; i++)
            result.Add(ParseRow(dataRows[i], firstRowNumber + i, mapping, byName, defaults));
        return result;
    }

    private static ParsedCsvRow ParseRow(string[] cells, int rowNumber, CsvColumnMapping mapping, ILookup<string, CsvCategory> byName, CsvDefaults defaults)
    {
        var errors = new List<string>();
        string? Cell(int? index) => index is { } i && i >= 0 && i < cells.Length && cells[i].Length > 0 ? cells[i] : null;

        DateOnly? date = null;
        if (CsvValueParser.TryParseDate(Cell(mapping.Date), out var d))
            date = d;
        else
            errors.Add(Cell(mapping.Date) is null ? "Немає дати" : $"Невідомий формат дати «{Cell(mapping.Date)}»");

        decimal? amount = null;
        TransactionType? type = null;
        if (CsvValueParser.TryParseAmount(Cell(mapping.Amount), out var signed) && signed != 0 && Money.IsValid(Math.Abs(signed)))
        {
            amount = Math.Abs(signed);
            type = ParseType(Cell(mapping.Type)) ?? (signed < 0 ? TransactionType.Expense : TransactionType.Income);
            if (type == TransactionType.Transfer)
            {
                errors.Add("Перекази не імпортуються");
                type = null;
            }
        }
        else
        {
            errors.Add(Cell(mapping.Amount) is null ? "Немає суми" : $"Некоректна сума «{Cell(mapping.Amount)}»");
        }

        var description = Cell(mapping.Description);
        if (description is { Length: > 500 })
            description = description[..500];

        Guid? categoryId = null;
        if (type is { } t)
        {
            var categoryType = t == TransactionType.Income ? CategoryType.Income : CategoryType.Expense;
            var name = Cell(mapping.Category)?.Trim().ToLowerInvariant();
            categoryId = (name is null ? null : byName[name].FirstOrDefault(c => c.Type == categoryType)?.Id)
                ?? (categoryType == CategoryType.Income ? defaults.IncomeCategoryId : defaults.ExpenseCategoryId);
            if (categoryId is null)
                errors.Add(name is null ? "Оберіть категорію за замовчуванням" : $"Категорію «{Cell(mapping.Category)}» не знайдено");
        }

        return new ParsedCsvRow(rowNumber, date, type, amount, description, categoryId, errors);
    }

    private static TransactionType? ParseType(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        null => null,
        "витрата" or "expense" or "витрати" => TransactionType.Expense,
        "дохід" or "income" or "доходи" => TransactionType.Income,
        "переказ" or "transfer" => TransactionType.Transfer,
        _ => null,
    };
}
