namespace Finance.Api.Domain.Csv;

public sealed record DuplicateKey(DateOnly Date, decimal Amount, string Description)
{
    public static DuplicateKey Of(DateOnly date, decimal amount, string? description) =>
        new(date, amount, string.Join(' ', (description ?? "").ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)));
}

/// <summary>
/// A row is a likely duplicate when an operation with the same date, amount and description (case and spacing ignored)
/// already exists on the account, or appears earlier in the same file.
/// </summary>
public static class CsvDuplicateDetector
{
    public static IReadOnlySet<int> Find(IReadOnlyList<ParsedCsvRow> rows, IEnumerable<DuplicateKey> existing)
    {
        var seen = new HashSet<DuplicateKey>(existing);
        var duplicates = new HashSet<int>();
        foreach (var row in rows)
        {
            if (row.Date is not { } date || row.Amount is not { } amount)
                continue;
            if (!seen.Add(DuplicateKey.Of(date, amount, row.Description)))
                duplicates.Add(row.RowNumber);
        }
        return duplicates;
    }
}
