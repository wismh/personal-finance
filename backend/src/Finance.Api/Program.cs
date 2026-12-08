using Finance.Api.Data.Seed;
using Finance.Api.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApi(builder.Configuration)
    .AddDataAccess()
    .AddAuth(builder.Configuration)
    .AddBackgroundJobs(builder.Configuration)
    .AddTrustedProxies(builder.Configuration);
builder.Services.Configure<DemoSettings>(builder.Configuration.GetSection(DemoSettings.Section));

var app = builder.Build();

await app.ApplyMigrationsAsync();
await app.SeedDemoDataAsync();

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapOpenApi();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "Finance API v1");
    options.RoutePrefix = "swagger";
});

app.UseCors(ServiceRegistration.FrontendCors);
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

public partial class Program;
