using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Finance.Api.DTOs;
using Finance.Api.Entities;
using Finance.IntegrationTests.Infrastructure;

namespace Finance.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class CsvImportExportTests(ApiFactory factory)
{
    private static MultipartFormDataContent Form(byte[] file, Guid accountId, params (string Name, string Value)[] fields)
    {
        var form = new MultipartFormDataContent();
        var content = new ByteArrayContent(file);
        content.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        form.Add(content, "file", "bank.csv");
        form.Add(new StringContent(accountId.ToString()), "accountId");
        foreach (var (name, value) in fields)
            form.Add(new StringContent(value), name);
        return form;
    }

    [Fact]
    public async Task Preview_flags_errors_and_duplicates_then_commit_imports_the_confirmed_rows()
    {
        var user = await factory.RegisterUserAsync();
        var account = await user.CreateAccountAsync("Картка", "UAH", 1_000m);
        var other = await user.CategoryAsync("Інші витрати");
        await user.AddExpenseAsync(account.Id, 250m, new DateOnly(2026, 3, 5), description: "Сільпо");

        var csv = "Дата;Опис;Сума;Категорія\n05.03.2026;сільпо;-250,00;Продукти\n06.03.2026;Аптека;-120,5;Здоров'я\n"
            + "07.03.2026;Зарплата;30 000;Зарплата\n32.03.2026;Зламаний;-1;\n08.03.2026;Без категорії;-15;Хобі\n";
        var response = await user.Client.PostAsync("/api/import/preview",
            Form(Encoding.UTF8.GetBytes(csv), account.Id, ("defaultExpenseCategoryId", other.Id.ToString())));
        var preview = await response.ReadAsync<ImportPreviewDto>();

        Assert.True(preview.MappingComplete);
        Assert.Equal(";", preview.Delimiter);
        Assert.Equal((5, 4, 1), (preview.TotalRows, preview.ValidRows, preview.DuplicateRows));
        Assert.True(preview.Rows[0].IsDuplicate);
        Assert.NotEmpty(preview.Rows[3].Errors);
        Assert.Equal(other.Id, preview.Rows[4].CategoryId);
        Assert.Equal(TransactionType.Income, preview.Rows[2].Type);

        // The user unticks the duplicate; broken rows cannot be sent.
        var confirmed = preview.Rows.Where(r => r.Errors.Count == 0 && !r.IsDuplicate)
            .Select(r => new ImportRowRequest(r.RowNumber, r.Date!.Value, r.Type!.Value, r.Amount!.Value, r.CategoryId!.Value, r.Description))
            .ToList();
        var result = await user.Client.PostAsync<ImportCommitResult>("/api/import/commit", new ImportCommitRequest(account.Id, confirmed));

        Assert.Equal(3, result.Imported);
        var balance = (await user.Client.GetAsync<AccountDto>($"/api/accounts/{account.Id}")).Balance;
        Assert.Equal(1_000m - 250m - 120.5m + 30_000m - 15m, balance);
    }

    [Fact]
    public async Task Commit_is_all_or_nothing()
    {
        var user = await factory.RegisterUserAsync();
        var account = await user.CreateAccountAsync();
        var food = await user.CategoryAsync("Продукти");
        var salary = await user.CategoryAsync("Зарплата");

        var response = await user.Client.PostJsonAsync("/api/import/commit", new ImportCommitRequest(account.Id,
        [
            new ImportRowRequest(2, new DateOnly(2026, 3, 1), TransactionType.Expense, 10m, food.Id, null),
            new ImportRowRequest(3, new DateOnly(2026, 3, 1), TransactionType.Expense, 10m, salary.Id, null),
        ]));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Рядок 3", await response.Content.ReadAsStringAsync());
        Assert.Equal(0, (await user.Client.GetAsync<PagedResult<TransactionDto>>("/api/transactions")).TotalCount);
    }

    [Fact]
    public async Task Preview_rejects_foreign_accounts_and_reports_incomplete_mapping()
    {
        var owner = await factory.RegisterUserAsync();
        var intruder = await factory.RegisterUserAsync();
        var account = await owner.CreateAccountAsync();
        var file = Encoding.UTF8.GetBytes("foo,bar\n1,2\n");

        var foreign = await intruder.Client.PostAsync("/api/import/preview", Form(file, account.Id));
        Assert.Equal(HttpStatusCode.BadRequest, foreign.StatusCode);

        var preview = await (await owner.Client.PostAsync("/api/import/preview", Form(file, account.Id))).ReadAsync<ImportPreviewDto>();
        Assert.False(preview.MappingComplete);
        Assert.Equal(["foo", "bar"], preview.Headers);

        var mapped = await (await owner.Client.PostAsync("/api/import/preview",
            Form(Encoding.UTF8.GetBytes("d,a\n2026-03-01,-5\n"), account.Id, ("dateColumn", "0"), ("amountColumn", "1"), ("descriptionColumn", "-1")))).ReadAsync<ImportPreviewDto>();
        Assert.True(mapped.MappingComplete);
        Assert.Equal("Оберіть категорію за замовчуванням", Assert.Single(mapped.Rows).Errors.Single());
    }

    [Fact]
    public async Task Export_respects_filters_and_isolation()
    {
        var user = await factory.RegisterUserAsync();
        var other = await factory.RegisterUserAsync();
        var account = await user.CreateAccountAsync();
        await user.AddExpenseAsync(account.Id, 99.9m, new DateOnly(2026, 3, 5), description: "Березень");
        await user.AddExpenseAsync(account.Id, 10m, new DateOnly(2026, 4, 5), description: "Квітень");
        await other.AddExpenseAsync((await other.CreateAccountAsync()).Id, 1m, new DateOnly(2026, 3, 6), description: "Чуже");

        var response = await user.Client.GetAsync("/api/transactions/export?from=2026-03-01&to=2026-03-31");

        response.EnsureSuccessStatusCode();
        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
        Assert.EndsWith(".csv", response.Content.Headers.ContentDisposition?.FileNameStar ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"'));
        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.Equal(Encoding.UTF8.GetPreamble(), bytes[..3]);
        var lines = Encoding.UTF8.GetString(bytes[3..]).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, lines.Length);
        Assert.Equal("05.03.2026;Витрата;Картка;Продукти;-99,90;UAH;;;;Березень", lines[1]);
    }
}
