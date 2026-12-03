using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Finance.Api.DTOs;
using Finance.Api.Entities;

namespace Finance.IntegrationTests.Infrastructure;

public sealed record TestUser(HttpClient Client, UserDto User, string AccessToken);

public static class TestApi
{
    public const string Password = "Passw0rd!";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public static string NewEmail() => $"user-{Guid.NewGuid():N}@example.com";

    /// <summary>Registers a fresh user and returns a client that sends its access token.</summary>
    public static async Task<TestUser> RegisterUserAsync(this ApiFactory factory, string baseCurrency = "UAH")
    {
        var client = factory.CreateApiClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(NewEmail(), Password, baseCurrency, "Europe/Kyiv"));
        await response.EnsureSuccessAsync();
        var auth = (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return new TestUser(client, auth.User, auth.AccessToken);
    }

    public static async Task EnsureSuccessAsync(this HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"{(int)response.StatusCode} {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
    }

    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response)
    {
        await response.EnsureSuccessAsync();
        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    public static Task<HttpResponseMessage> PostJsonAsync(this HttpClient client, string url, object body) => client.PostAsJsonAsync(url, body, Json);

    public static Task<HttpResponseMessage> PutJsonAsync(this HttpClient client, string url, object body) => client.PutAsJsonAsync(url, body, Json);

    public static async Task<T> PutAsync<T>(this HttpClient client, string url, object body) => await (await client.PutJsonAsync(url, body)).ReadAsync<T>();

    public static async Task<T> GetAsync<T>(this HttpClient client, string url) => await (await client.GetAsync(url)).ReadAsync<T>();

    public static async Task<T> PostAsync<T>(this HttpClient client, string url, object body) =>
        await (await client.PostJsonAsync(url, body)).ReadAsync<T>();

    /// <summary>Value of the refresh_token cookie set by a response, or null if it was not set.</summary>
    public static string? RefreshCookieFrom(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var values))
            return null;
        foreach (var header in values)
        {
            var pair = header.Split(';')[0];
            if (pair.StartsWith("refresh_token=", StringComparison.Ordinal))
                return pair["refresh_token=".Length..];
        }
        return null;
    }
}

/// <summary>Shortcuts for building test data through the public API.</summary>
public static class TestData
{
    public static Task<AccountDto> CreateAccountAsync(this TestUser user, string name = "Картка", string currency = "UAH",
        decimal initialBalance = 0m, AccountType type = AccountType.DebitCard) =>
        user.Client.PostAsync<AccountDto>("/api/accounts", new CreateAccountRequest(name, type, currency, initialBalance));

    public static async Task<CategoryDto> CategoryAsync(this TestUser user, string name) =>
        (await user.Client.GetAsync<List<CategoryDto>>("/api/categories")).Single(c => c.Name == name);

    public static Task<HttpResponseMessage> AddTransactionAsync(this TestUser user, TransactionType type, Guid accountId,
        decimal amount, DateOnly date, Guid? categoryId = null, Guid? toAccountId = null, decimal? toAmount = null, string? description = null) =>
        user.Client.PostJsonAsync("/api/transactions",
            new SaveTransactionRequest(type, accountId, toAccountId, categoryId, amount, toAmount, date, description));

    public static async Task<SaveTransactionResponse> AddExpenseAsync(this TestUser user, Guid accountId, decimal amount,
        DateOnly date, string category = "Продукти", string? description = null) =>
        await (await user.AddTransactionAsync(TransactionType.Expense, accountId, amount, date,
            (await user.CategoryAsync(category)).Id, description: description)).ReadAsync<SaveTransactionResponse>();

    public static async Task<SaveTransactionResponse> AddIncomeAsync(this TestUser user, Guid accountId, decimal amount,
        DateOnly date, string category = "Зарплата", string? description = null) =>
        await (await user.AddTransactionAsync(TransactionType.Income, accountId, amount, date,
            (await user.CategoryAsync(category)).Id, description: description)).ReadAsync<SaveTransactionResponse>();

    public static async Task<SaveTransactionResponse> AddTransferAsync(this TestUser user, Guid from, Guid to, decimal amount,
        DateOnly date, decimal? toAmount = null) =>
        await (await user.AddTransactionAsync(TransactionType.Transfer, from, amount, date,
            toAccountId: to, toAmount: toAmount)).ReadAsync<SaveTransactionResponse>();
}
