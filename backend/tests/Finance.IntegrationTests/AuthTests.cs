using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Finance.Api.Data;
using Finance.Api.DTOs;
using Finance.Api.Entities;
using Finance.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Finance.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class AuthTests(ApiFactory factory)
{
    private HttpClient ManualCookieClient() => factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        HandleCookies = false,
    });

    private static HttpRequestMessage RefreshRequest(string? cookie)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        if (cookie is not null)
            request.Headers.Add("Cookie", $"refresh_token={cookie}");
        return request;
    }

    [Fact]
    public async Task Register_returns_access_token_sets_httpOnly_refresh_cookie_and_seeds_categories()
    {
        using var client = ManualCookieClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(TestApi.NewEmail(), TestApi.Password, "USD", null));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.ReadAsync<AuthResponse>();
        Assert.False(string.IsNullOrEmpty(body.AccessToken));
        Assert.Equal("USD", body.User.Settings.BaseCurrency);

        var setCookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), h => h.StartsWith("refresh_token="));
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api/auth", setCookie, StringComparison.OrdinalIgnoreCase);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var categories = await db.Categories.IgnoreQueryFilters().Where(c => c.UserId == body.User.Id).ToListAsync();
        Assert.Contains(categories, c => c.Name == "Продукти" && c.Type == CategoryType.Expense);
        Assert.Contains(categories, c => c.Name == "Зарплата" && c.Type == CategoryType.Income);
    }

    [Fact]
    public async Task Register_rejects_duplicate_email_and_weak_password()
    {
        using var client = ManualCookieClient();
        var email = TestApi.NewEmail();
        await (await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, TestApi.Password, null, null))).EnsureSuccessAsync();

        var duplicate = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email.ToUpperInvariant(), TestApi.Password, null, null));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("application/problem+json", duplicate.Content.Headers.ContentType?.MediaType);

        var weak = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(TestApi.NewEmail(), "short", null, null));
        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
        var problem = await weak.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.True(problem!.Errors.ContainsKey("password"));
    }

    [Fact]
    public async Task Login_with_wrong_password_returns_401_problem()
    {
        using var client = ManualCookieClient();
        var email = TestApi.NewEmail();
        await (await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, TestApi.Password, null, null))).EnsureSuccessAsync();

        var ok = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, TestApi.Password));
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);

        var bad = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "Wrong-passw0rd"));
        Assert.Equal(HttpStatusCode.Unauthorized, bad.StatusCode);
        var problem = await bad.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Невірний email або пароль", problem!.Detail);
    }

    [Fact]
    public async Task Refresh_rotates_cookie_and_reusing_old_token_revokes_the_whole_session()
    {
        using var client = ManualCookieClient();
        var register = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(TestApi.NewEmail(), TestApi.Password, null, null));
        var first = TestApi.RefreshCookieFrom(register)!;

        var refreshed = await client.SendAsync(RefreshRequest(first));
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var second = TestApi.RefreshCookieFrom(refreshed)!;
        Assert.NotEqual(first, second);
        var auth = await refreshed.ReadAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/me")).StatusCode);

        // The old token is presented again: treated as theft, so the current token stops working too.
        var reuse = await client.SendAsync(RefreshRequest(first));
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);

        var afterReuse = await client.SendAsync(RefreshRequest(second));
        Assert.Equal(HttpStatusCode.Unauthorized, afterReuse.StatusCode);
    }

    [Fact]
    public async Task Refresh_works_through_the_cookie_jar_like_a_browser()
    {
        using var client = factory.CreateApiClient();
        await (await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(TestApi.NewEmail(), TestApi.Password, null, null))).EnsureSuccessAsync();

        for (var i = 0; i < 3; i++)
        {
            var response = await client.PostAsync("/api/auth/refresh", null);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    [Fact]
    public async Task Logout_revokes_refresh_token()
    {
        using var client = ManualCookieClient();
        var register = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(TestApi.NewEmail(), TestApi.Password, null, null));
        var cookie = TestApi.RefreshCookieFrom(register)!;

        var logout = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
        logout.Headers.Add("Cookie", $"refresh_token={cookie}");
        Assert.Equal(HttpStatusCode.NoContent, (await client.SendAsync(logout)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(RefreshRequest(cookie))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(RefreshRequest(null))).StatusCode);
    }

    [Fact]
    public async Task Protected_endpoints_require_access_token()
    {
        using var client = factory.CreateApiClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/me")).StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-token");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/me")).StatusCode);
    }

    [Fact]
    public async Task Settings_can_be_updated()
    {
        var user = await factory.RegisterUserAsync();

        var response = await user.Client.PutAsJsonAsync("/api/me/settings", new UpdateSettingsRequest("EUR", "Europe/Warsaw", "yyyy-MM-dd", "dark"));
        var updated = await response.ReadAsync<UserDto>();

        Assert.Equal(new UserSettingsDto("EUR", "Europe/Warsaw", "yyyy-MM-dd", "dark"), updated.Settings);
        var invalid = await user.Client.PutAsJsonAsync("/api/me/settings", new UpdateSettingsRequest("XXX", "Mars/Base", "yyyy", "pink"));
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    [Fact]
    public async Task Auth_endpoints_are_rate_limited()
    {
        using var limited = factory.WithWebHostBuilder(b => b.UseSetting("RateLimiting:AuthPermitLimit", "3"));
        using var client = limited.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 5; i++)
            statuses.Add((await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("nobody@example.com", "whatever1"))).StatusCode);

        Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized,
            HttpStatusCode.TooManyRequests, HttpStatusCode.TooManyRequests], statuses);
    }

    [Fact]
    public async Task Rate_limit_is_per_client_behind_the_proxy()
    {
        using var limited = factory.WithWebHostBuilder(b => b.UseSetting("RateLimiting:AuthPermitLimit", "2"));
        using var client = limited.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        async Task<HttpStatusCode> LoginFrom(string clientIp)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
            {
                Content = JsonContent.Create(new LoginRequest("nobody@example.com", "whatever1")),
            };
            // What nginx sends: the real client address in X-Forwarded-For.
            request.Headers.Add("X-Forwarded-For", clientIp);
            return (await client.SendAsync(request)).StatusCode;
        }

        Assert.Equal(HttpStatusCode.Unauthorized, await LoginFrom("203.0.113.10"));
        Assert.Equal(HttpStatusCode.Unauthorized, await LoginFrom("203.0.113.10"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await LoginFrom("203.0.113.10"));
        // Another user behind the same proxy has a limit of their own.
        Assert.Equal(HttpStatusCode.Unauthorized, await LoginFrom("198.51.100.20"));
    }
}
