using System.Globalization;
using System.Text.RegularExpressions;

namespace Finance.Api.Domain.Csv;

/// <summary>Lenient parsing of dates and amounts as banks and spreadsheets write them.</summary>
public static partial class CsvValueParser
{
    private static readonly string[] DateFormats = ["dd.MM.yyyy", "d.M.yyyy", "yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy", "dd.MM.yy"];

    /// <summary>Accepts dd.MM.yyyy, yyyy-MM-dd and dd/MM/yyyy, optionally followed by a time ("05.03.2026 14:20:00").</summary>
    public static bool TryParseDate(string? value, out DateOnly date)
    {
        date = default;
        if (string.IsNullOrWhiteSpace(value))
            return false;
        var datePart = value.Trim().Split([' ', 'T'], 2)[0];
        return DateOnly.TryParseExact(datePart, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    /// <summary>
    /// Accepts "1 234,56", "-1234.56", "1,234.56", "1.234,56", "+500", "−12,00 ₴". With both separators present the last one
    /// is the decimal separator; a lone comma is decimal (uk-UA). Returns false for anything else.
    /// </summary>
    public static bool TryParseAmount(string? value, out decimal amount)
    {
        amount = 0;
        if (string.IsNullOrWhiteSpace(value))
            return false;
        var s = Noise().Replace(value.Replace((char)0x2212, '-'), "");
        var lastComma = s.LastIndexOf(',');
        var lastDot = s.LastIndexOf('.');
        if (lastComma >= 0 && lastDot >= 0)
            s = lastComma > lastDot ? s.Replace(".", "").Replace(',', '.') : s.Replace(",", "");
        else if (lastComma >= 0)
        {
            if (s.Count(c => c == ',') > 1)
                return false;
            s = s.Replace(',', '.');
        }
        else if (s.Count(c => c == '.') > 1)
            return false;

        return StrictNumber().IsMatch(s)
            && decimal.TryParse(s, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount);
    }

    // Whitespace (incl. no-break spaces used as group separators), currency symbols and codes.
    [GeneratedRegex(@"\s|[₴$€£]|UAH|USD|EUR|PLN|GBP|CHF|грн\.?", RegexOptions.IgnoreCase)]
    private static partial Regex Noise();

    [GeneratedRegex(@"^[+-]?\d+(\.\d+)?$")]
    private static partial Regex StrictNumber();
}
