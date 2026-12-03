using Finance.Api.Common;
using Finance.Api.Repositories;
using Microsoft.Extensions.Options;

namespace Finance.Api.BackgroundJobs;

public sealed class BackgroundJobSettings
{
    public const string Section = "BackgroundJobs";

    public bool Enabled { get; set; } = true;
    public int ExchangeRateSyncHours { get; set; } = 6;
    /// <summary>On each run, missing rates for this many past days are downloaded too.</summary>
    public int ExchangeRateBackfillDays { get; set; } = 14;
    public int RecurringIntervalMinutes { get; set; } = 60;
}

/// <summary>Keeps the exchange_rates table current with NBU rates. Failures are logged and retried on the next run.</summary>
public sealed class ExchangeRateSyncService(
    IServiceScopeFactory scopes,
    IOptions<BackgroundJobSettings> settings,
    TimeProvider time,
    ILogger<ExchangeRateSyncService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!settings.Value.Enabled)
            return;

        using var timer = new PeriodicTimer(TimeSpan.FromHours(settings.Value.ExchangeRateSyncHours), time);
        do
        {
            try
            {
                await SyncAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Exchange rate sync failed; will retry on the next run");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public async Task SyncAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<ExchangeRateRepository>();
        var client = scope.ServiceProvider.GetRequiredService<NbuRateClient>();

        var today = TimeZones.Today(time, "Europe/Kyiv");
        var from = today.AddDays(-settings.Value.ExchangeRateBackfillDays);
        // NBU returns all currencies for a date at once, so missing USD dates drive the backfill.
        var missing = await repository.MissingDatesAsync("USD", from, today, ct);
        var saved = 0;
        foreach (var date in missing)
            saved += await repository.UpsertAsync(await client.GetRatesAsync(date, ct), ct);
        if (saved > 0)
            logger.LogInformation("Saved {Count} exchange rates for {Days} day(s)", saved, missing.Count);
    }
}
