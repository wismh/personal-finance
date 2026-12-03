using System.Globalization;
using System.Text;
using Finance.Api.DTOs;
using Finance.Api.Entities;

namespace Finance.Api.Domain.Csv;

/// <summary>Excel-friendly export for the uk-UA locale: UTF-8 with BOM, <c>;</c> delimiter, decimal comma, dd.MM.yyyy.</summary>
public static class CsvTransactionWriter
{
    public static readonly string[] Header =
        ["Дата", "Тип", "Рахунок", "Категорія", "Сума", "Валюта", "Рахунок зарахування", "Сума зарахування", "Валюта зарахування", "Опис"];

    private static readonly CultureInfo Number = new("uk-UA") { NumberFormat = { NumberGroupSeparator = "", NumberDecimalSeparator = "," } };

    public static byte[] Write(IEnumerable<TransactionDto> transactions)
    {
        var sb = new StringBuilder();
        AppendRow(sb, Header);
        foreach (var t in transactions)
        {
            AppendRow(sb,
            [
                t.Date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture),
                TypeName(t.Type),
                t.AccountName,
                t.CategoryName ?? "",
                // Expenses are negative so the file re-imports with the right type and sums correctly in Excel.
                Format(t.Type == TransactionType.Expense ? -t.Amount : t.Amount),
                t.Currency,
                t.ToAccountName ?? "",
                t.ToAccountId is null ? "" : Format(t.ToAmount ?? t.Amount),
                t.ToCurrency ?? "",
                t.Description ?? "",
            ]);
        }
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(sb.ToString())];
    }

    public static string TypeName(TransactionType type) => type switch
    {
        TransactionType.Income => "Дохід",
        TransactionType.Expense => "Витрата",
        _ => "Переказ",
    };

    private static string Format(decimal value) => value.ToString("0.00", Number);

    private static void AppendRow(StringBuilder sb, IReadOnlyList<string> cells)
    {
        for (var i = 0; i < cells.Count; i++)
        {
            if (i > 0)
                sb.Append(';');
            sb.Append(Escape(cells[i]));
        }
        sb.Append("\r\n");
    }

    /// <summary>
    /// Quotes fields with delimiters, quotes or line breaks. A leading <c>= + - @</c> in text would make Excel evaluate a
    /// formula (CSV injection), so such text gets a leading apostrophe; numbers are written by us and never escaped.
    /// </summary>
    private static string Escape(string value)
    {
        if (value.Length > 0 && value[0] is '=' or '+' or '@' or '\t' or '\r' || (value.Length > 1 && value[0] == '-' && !char.IsDigit(value[1])))
            value = "'" + value;
        return value.IndexOfAny([';', '"', '\n', '\r']) >= 0 ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
    }
}
