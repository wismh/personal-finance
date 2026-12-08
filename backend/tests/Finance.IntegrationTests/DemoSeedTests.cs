using System.Net;
using Finance.Api.Data.Seed;
using Finance.Api.DTOs;
using Finance.Api.Entities;
using Finance.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Finance.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class DemoSeedTests(ApiFactory factory) : IAsyncLifetime
{
    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    /// <summary>The exchange rate table is shared by all tests: drop the demo's fallback rates so other tests see only TestRates.</summary>
    public async ValueTask DisposeAsync()
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        await using var cmd = new NpgsqlCommand("DELETE FROM exchange_rates WHERE source = 'seed'", connection);
        await cmd.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task Demo_account_gets_half_a_year_of_consistent_data_once()
    {
        var settings = new DemoSettings { Demo = true, DemoEmail = TestApi.NewEmail(), DemoPassword = "Demo1234" };
        for (var run = 0; run < 2; run++)
        {
            await using var scope = factory.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync(settings, CancellationToken.None);
        }

        var client = factory.CreateApiClient();
        var login = await client.PostAsync<AuthResponse>("/api/auth/login", new LoginRequest(settings.DemoEmail, settings.DemoPassword));
        client.DefaultRequestHeaders.Authorization = new("Bearer", login.AccessToken);

        var accounts = await client.GetAsync<List<AccountDto>>("/api/accounts");
        Assert.Equal(4, accounts.Count);
        // Only a credit card may be in the red; cash, debit card and savings must stay non-negative.
        Assert.All(accounts.Where(a => a.Type != AccountType.CreditCard), a => Assert.True(a.Balance >= 0, $"{a.Name}: {a.Balance}"));
        var templates = await client.GetAsync<List<RecurringTemplateDto>>("/api/recurring");
        Assert.Equal(5, templates.Count);
        Assert.All(templates, t => Assert.True(t.NextRunDate > DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1))));
        var transactions = await client.GetAsync<PagedResult<TransactionDto>>("/api/transactions?pageSize=1");
        Assert.InRange(transactions.TotalCount, 150, 600); // not doubled by the second run
        Assert.Equal(4, (await client.GetAsync<BudgetsResponse>("/api/budgets")).Items.Count);

        var series = await client.GetAsync<TimeseriesDto>("/api/analytics/timeseries?from=2025-01-01&to=2030-12-31&granularity=Month");
        Assert.True(series.Points.Count(p => p.Income > 0) >= 5);
        var summary = await client.GetAsync<AnalyticsSummaryDto>("/api/analytics/summary");
        Assert.False(summary.MissingRates);
    }

    [Fact]
    public async Task Demo_endpoint_is_hidden_when_seeding_is_off()
    {
        var response = await factory.CreateApiClient().GetAsync("/api/demo");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
