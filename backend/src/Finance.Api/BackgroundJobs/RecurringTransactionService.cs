using Microsoft.Extensions.Options;

namespace Finance.Api.BackgroundJobs;

/// <summary>Runs <see cref="RecurringTransactionProcessor"/> on start-up and then every hour (configurable).</summary>
public sealed class RecurringTransactionService(
    IServiceScopeFactory scopes,
    IOptions<BackgroundJobSettings> settings,
    TimeProvider time,
    ILogger<RecurringTransactionService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!settings.Value.Enabled)
            return;

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(settings.Value.RecurringIntervalMinutes), time);
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<RecurringTransactionProcessor>().ProcessDueAsync(null, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Recurring job failed; will retry on the next run");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
