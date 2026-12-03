namespace Finance.Api.Domain.Csv;

/// <summary>Zero-based column indexes; null = the file has no such column.</summary>
public sealed record CsvColumnMapping(int? Date, int? Amount, int? Description, int? Category, int? Type)
{
    private static readonly string[] DateNames = ["дата", "date", "дата операції", "transaction date"];
    private static readonly string[] AmountNames = ["сума", "amount", "сума операції", "sum"];
    private static readonly string[] DescriptionNames = ["опис", "description", "коментар", "comment", "призначення", "деталі операції", "details", "notes"];
    private static readonly string[] CategoryNames = ["категорія", "category"];
    private static readonly string[] TypeNames = ["тип", "type"];

    public bool IsComplete => Date is not null && Amount is not null;

    /// <summary>Guesses the mapping from header names (case- and space-insensitive; exact names first, then prefixes).</summary>
    public static CsvColumnMapping Detect(IReadOnlyList<string> header)
    {
        var normalized = header.Select(h => h.Trim().ToLowerInvariant()).ToArray();
        return new CsvColumnMapping(Find(DateNames), Find(AmountNames), Find(DescriptionNames), Find(CategoryNames), Find(TypeNames));

        int? Find(string[] names)
        {
            var exact = Array.FindIndex(normalized, h => names.Contains(h));
            if (exact >= 0)
                return exact;
            var prefix = Array.FindIndex(normalized, h => names.Any(n => h.StartsWith(n, StringComparison.Ordinal)));
            return prefix >= 0 ? prefix : null;
        }
    }
}
