using System.Text;

namespace Finance.Api.Domain.Csv;

public sealed record CsvTable(char Delimiter, IReadOnlyList<string[]> Rows);

/// <summary>
/// Minimal RFC 4180 reader: quoted fields with doubled quotes and line breaks inside, CRLF/LF, UTF-8 BOM.
/// The delimiter (<c>;</c>, <c>,</c> or tab) is detected from the first line.
/// </summary>
public static class CsvReader
{
    private static readonly char[] Candidates = [';', ',', '\t'];

    public static CsvTable Read(string text)
    {
        if (text.Length > 0 && text[0] == (char)0xFEFF)
            text = text[1..];
        var delimiter = DetectDelimiter(text);
        return new CsvTable(delimiter, Parse(text, delimiter));
    }

    /// <summary>The candidate that occurs most often outside quotes in the first line; <c>;</c> wins ties (Excel in the uk-UA locale).</summary>
    public static char DetectDelimiter(string text)
    {
        var counts = new int[Candidates.Length];
        var inQuotes = false;
        foreach (var c in text)
        {
            if (c == '"')
                inQuotes = !inQuotes;
            else if (!inQuotes && c is '\n' or '\r')
                break;
            else if (!inQuotes && Array.IndexOf(Candidates, c) is var i and >= 0)
                counts[i]++;
        }
        var best = 0;
        for (var i = 1; i < counts.Length; i++)
        {
            if (counts[i] > counts[best])
                best = i;
        }
        return Candidates[best];
    }

    private static List<string[]> Parse(string text, char delimiter)
    {
        var rows = new List<string[]>();
        var row = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        var rowHasContent = false;

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (inQuotes)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else if (c == '"')
                    inQuotes = false;
                else
                    field.Append(c);
                continue;
            }

            if (c == '"')
            {
                inQuotes = true;
                rowHasContent = true;
            }
            else if (c == delimiter)
            {
                row.Add(field.ToString());
                field.Clear();
                rowHasContent = true;
            }
            else if (c is '\r' or '\n')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                    i++;
                EndRow();
            }
            else
            {
                field.Append(c);
                rowHasContent |= !char.IsWhiteSpace(c);
            }
        }
        EndRow();
        return rows;

        void EndRow()
        {
            row.Add(field.ToString());
            field.Clear();
            // Blank lines (common at the end of exported files) are skipped.
            if (rowHasContent)
                rows.Add(row.Select(f => f.Trim()).ToArray());
            row = [];
            rowHasContent = false;
        }
    }
}
