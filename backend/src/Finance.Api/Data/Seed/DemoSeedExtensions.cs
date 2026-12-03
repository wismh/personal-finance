using Microsoft.Extensions.Options;

namespace Finance.Api.Data.Seed;

public static class DemoSeedExtensions
{
    public static async Task SeedDemoDataAsync(this WebApplication app)
    {
        var settings = app.Services.GetRequiredService<IOptions<DemoSettings>>().Value;
        if (!settings.Demo)
            return;

        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync(settings, app.Lifetime.ApplicationStopping);
    }
}
