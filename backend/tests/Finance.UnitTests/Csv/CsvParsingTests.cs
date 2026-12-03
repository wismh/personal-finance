using System.Text;
using Finance.Api.Domain.Csv;
using Finance.Api.DTOs;
using Finance.Api.Entities;

namespace Finance.UnitTests.Csv;

public sealed class CsvReaderTests
{
    [Fact]
    public void Strips_bom_detects_semicolon_and_handles_quotes_and_blank_lines()
    {
        var text = (char)0xFEFF + "Дата;Сума;Опис\r\n05.03.2026;-120,50;\"Кава; круасан\"\r\n\r\n06.03.2026;1000;\"Він сказав \"\"привіт\"\"\nі пішов\"\r\n";

        var table = CsvReader.Read(text);

        Assert.Equal(';', table.Delimiter);
        Assert.Equal(3, table.Rows.Count);
        Assert.Equal(["Дата", "Сума", "Опис"], table.Rows[0]);
        Assert.Equal("Кава; круасан", table.Rows[1][2]);
        Assert.Equal("Він сказав \"привіт\"\nі пішов", table.Rows[2][2]);
    }

    [Theory]
    [InlineData("a,b,c\n1,2,3", ',')]
    [InlineData("a\tb\tc", '\t')]
    [InlineData("\"x;y\",b,c", ',')]
    [InlineData("single", ';')]
    public void Detects_delimiter_outside_quotes(string text, char expected) => Assert.Equal(expected, CsvReader.DetectDelimiter(text));
}

public sealed class CsvValueParserTests
{
    [Theory]
    [InlineData("1 234,56", 1234.56)]
    [InlineData("-1234.56", -1234.56)]
    [InlineData("1,234.56", 1234.56)]
    [InlineData("1.234,56", 1234.56)]
    [InlineData("+500", 500)]
    [InlineData("12,5 грн", 12.5)]
    [InlineData("100 UAH", 100)]
    public void Parses_amounts_in_common_formats(string input, double expected)
    {
        Assert.True(CsvValueParser.TryParseAmount(input, out var amount));
        Assert.Equal((decimal)expected, amount);
    }

    [Fact]
    public void Parses_unicode_minus_and_no_break_space_groups()
    {
        var input = (char)0x2212 + "1" + (char)0x00A0 + "200,00 ₴";
        Assert.True(CsvValueParser.TryParseAmount(input, out var amount));
        Assert.Equal(-1200m, amount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("1,2,3")]
    [InlineData("1.2.3")]
    [InlineData("12abc")]
    public void Rejects_non_numbers(string input) => Assert.False(CsvValueParser.TryParseAmount(input, out _));

    [Theory]
    [InlineData("05.03.2026")]
    [InlineData("5.3.2026")]
    [InlineData("2026-03-05")]
    [InlineData("05/03/2026")]
    [InlineData("05.03.2026 14:20:00")]
    [InlineData("2026-03-05T10:00:00")]
    public void Parses_supported_date_formats(string input)
    {
        Assert.True(CsvValueParser.TryParseDate(input, out var date));
        Assert.Equal(new DateOnly(2026, 3, 5), date);
    }

    [Theory]
    [InlineData("31.02.2026")]
    [InlineData("03-05-2026")]
    [InlineData("вчора")]
    public void Rejects_invalid_dates(string input) => Assert.False(CsvValueParser.TryParseDate(input, out _));
}

public sealed class CsvTransactionParserTests
{
    private static readonly CsvCategory Food = new(Guid.NewGuid(), "Продукти", CategoryType.Expense);
    private static readonly CsvCategory Salary = new(Guid.NewGuid(), "Зарплата", CategoryType.Income);
    private static readonly CsvCategory Other = new(Guid.NewGuid(), "Інші витрати", CategoryType.Expense);
    private static readonly CsvCategory[] Categories = [Food, Salary, Other];

    [Fact]
    public void Detects_columns_from_ukrainian_and_english_headers()
    {
        Assert.Equal(new CsvColumnMapping(0, 2, 1, 3, null), CsvColumnMapping.Detect(["Дата операції", "Опис", "Сума", "Категорія"]));
        Assert.Equal(new CsvColumnMapping(1, 0, null, null, 2), CsvColumnMapping.Detect(["Amount", "Date", "Type"]));
        Assert.False(CsvColumnMapping.Detect(["foo", "bar"]).IsComplete);
    }

    [Fact]
    public void Sign_gives_type_and_category_is_matched_by_name_or_default()
    {
        var mapping = new CsvColumnMapping(0, 1, 2, 3, null);
        string[][] rows =
        [
            ["05.03.2026", "-250,00", "Сільпо", "продукти"],
            ["06.03.2026", "30000", "Аванс", "Зарплата"],
            ["07.03.2026", "-99", "Невідоме", "Хобі"],
        ];

        var parsed = CsvTransactionParser.Parse(rows, mapping, Categories, new CsvDefaults(Other.Id, null));

        Assert.All(parsed, r => Assert.True(r.IsValid));
        Assert.Equal((TransactionType.Expense, 250m, Food.Id), (parsed[0].Type!.Value, parsed[0].Amount!.Value, parsed[0].CategoryId!.Value));
        Assert.Equal((TransactionType.Income, Salary.Id), (parsed[1].Type!.Value, parsed[1].CategoryId!.Value));
        Assert.Equal(Other.Id, parsed[2].CategoryId);
        Assert.Equal(2, parsed[0].RowNumber);
    }

    [Fact]
    public void Broken_rows_get_errors_without_stopping_the_rest()
    {
        var mapping = new CsvColumnMapping(0, 1, null, null, 2);
        string[][] rows =
        [
            ["32.01.2026", "-10"],
            ["01.02.2026", "abc"],
            ["01.02.2026"],
            ["01.02.2026", "10", "Переказ"],
            ["01.02.2026", "-10"],
            ["01.02.2026", "15", "витрата"],
        ];

        var parsed = CsvTransactionParser.Parse(rows, mapping, Categories, new CsvDefaults(Other.Id, null));

        Assert.Contains("формат дати", parsed[0].Errors[0]);
        Assert.Contains("Некоректна сума", parsed[1].Errors[0]);
        Assert.Equal("Немає суми", parsed[2].Errors[0]);
        Assert.Equal("Перекази не імпортуються", parsed[3].Errors[0]);
        Assert.True(parsed[4].IsValid);
        Assert.Equal(TransactionType.Expense, parsed[5].Type); // explicit type wins over the sign
        var income = CsvTransactionParser.Parse([["01.02.2026", "10"]], new CsvColumnMapping(0, 1, null, null, null), Categories, new CsvDefaults(Other.Id, null));
        Assert.Equal("Оберіть категорію за замовчуванням", income[0].Errors[0]);
    }

    [Fact]
    public void Duplicates_are_found_against_existing_rows_and_within_the_file()
    {
        var mapping = new CsvColumnMapping(0, 1, 2, null, null);
        string[][] rows = [["05.03.2026", "-250", "Сільпо  ТОВ"], ["05.03.2026", "-250", "Інше"], ["06.03.2026", "-1", "x"], ["06.03.2026", "-1", "X"]];
        var parsed = CsvTransactionParser.Parse(rows, mapping, Categories, new CsvDefaults(Other.Id, null));

        var duplicates = CsvDuplicateDetector.Find(parsed, [DuplicateKey.Of(new DateOnly(2026, 3, 5), 250m, "сільпо тов")]);

        Assert.Equal([2, 5], duplicates.Order());
    }
}

public sealed class CsvTransactionWriterTests
{
    private static TransactionDto Tx(TransactionType type, decimal amount, string? description, string? toAccount = null, decimal? toAmount = null) =>
        new(Guid.NewGuid(), type, new DateOnly(2026, 3, 5), amount, toAmount, Guid.NewGuid(), "Картка", "UAH",
            toAccount is null ? null : Guid.NewGuid(), toAccount, toAccount is null ? null : "USD",
            type == TransactionType.Transfer ? null : Guid.NewGuid(), type == TransactionType.Transfer ? null : "Продукти", "🛒", "#000",
            description, false, DateTimeOffset.UtcNow);

    [Fact]
    public void Writes_bom_semicolons_decimal_comma_and_negative_expenses()
    {
        var bytes = CsvTransactionWriter.Write([Tx(TransactionType.Expense, 1234.5m, "Кава; круасан"), Tx(TransactionType.Transfer, 4100m, null, "Долар", 100m)]);

        Assert.Equal(Encoding.UTF8.GetPreamble(), bytes[..3]);
        var lines = Encoding.UTF8.GetString(bytes[3..]).Split("\r\n");
        Assert.Equal(string.Join(';', CsvTransactionWriter.Header), lines[0]);
        Assert.Equal("05.03.2026;Витрата;Картка;Продукти;-1234,50;UAH;;;;\"Кава; круасан\"", lines[1]);
        Assert.Equal("05.03.2026;Переказ;Картка;;4100,00;UAH;Долар;100,00;USD;", lines[2]);
    }

    [Fact]
    public void Neutralises_formula_injection_in_text()
    {
        var text = Encoding.UTF8.GetString(CsvTransactionWriter.Write([Tx(TransactionType.Income, 1m, "=HYPERLINK(\"x\")")]));
        Assert.Contains(";\"'=HYPERLINK(\"\"x\"\")\"", text);
    }

    [Fact]
    public void Exported_file_round_trips_through_the_importer()
    {
        var bytes = CsvTransactionWriter.Write([Tx(TransactionType.Expense, 99.99m, "Обід"), Tx(TransactionType.Income, 500m, "Аванс")]);
        var table = CsvReader.Read(Encoding.UTF8.GetString(bytes));
        var mapping = CsvColumnMapping.Detect(table.Rows[0]);
        var categories = new[] { new CsvCategory(Guid.NewGuid(), "Продукти", CategoryType.Expense), new CsvCategory(Guid.NewGuid(), "Продукти", CategoryType.Income) };

        var rows = CsvTransactionParser.Parse(table.Rows.Skip(1).ToList(), mapping, categories, new CsvDefaults(null, null));

        Assert.All(rows, r => Assert.True(r.IsValid, string.Join(", ", r.Errors)));
        Assert.Equal((TransactionType.Expense, 99.99m, "Обід"), (rows[0].Type!.Value, rows[0].Amount!.Value, rows[0].Description));
        Assert.Equal(TransactionType.Income, rows[1].Type);
    }
}
