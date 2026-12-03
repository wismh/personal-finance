using System.Net.Http.Headers;
using System.Net.Http.Json;
using Finance.Api.DTOs;

namespace Finance.IntegrationTests.Infrastructure;

public sealed record TestUser(HttpClient Client, UserDto User, string AccessToken);

public static class TestApi
{
    public const string Password = "Passw0rd!";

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
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    public static async Task<T> GetAsync<T>(this HttpClient client, string url) => await (await client.GetAsync(url)).ReadAsync<T>();

    public static async Task<T> PostAsync<T>(this HttpClient client, string url, object body) =>
        await (await client.PostAsJsonAsync(url, body)).ReadAsync<T>();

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
