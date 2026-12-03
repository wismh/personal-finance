using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Finance.Api.Auth;
using Finance.Api.BackgroundJobs;
using Finance.Api.Common;
using Finance.Api.Data;
using Finance.Api.Entities;
using Finance.Api.Repositories;
using Finance.Api.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Finance.Api.Infrastructure;

public static class ServiceRegistration
{
    public const string FrontendCors = "frontend";

    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers(o => o.Filters.Add<ValidationFilter>())
            .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        services.AddProblemDetails();
        services.AddExceptionHandler<AppExceptionHandler>();
        services.AddOpenApi(o => o.AddDocumentTransformer<BearerSecurityTransformer>());
        services.AddValidatorsFromAssemblyContaining<Program>(ServiceLifetime.Singleton);
        services.AddHttpContextAccessor();
        services.AddSingleton(TimeProvider.System);

        services.AddCors(options => options.AddPolicy(FrontendCors, policy =>
            policy.WithOrigins(configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials()
                .WithExposedHeaders("Content-Disposition")));

        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");
        return services;
    }

    public static IServiceCollection AddDataAccess(this IServiceCollection services)
    {
        Dapper.DefaultTypeMap.MatchNamesWithUnderscores = true;
        services.AddDbContext<AppDbContext>((sp, options) =>
            options.UseNpgsql(ConnectionStrings.Normalize(sp.GetRequiredService<IConfiguration>().GetConnectionString("Default")))
                .UseSnakeCaseNamingConvention());
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        services.AddScoped<AccountBalanceRepository>();
        services.AddScoped<AccountService>();
        services.AddScoped<CategoryService>();
        services.AddScoped<TransactionService>();
        services.AddScoped<UserContextService>();
        services.AddScoped<ExchangeRateRepository>();
        services.AddScoped<BudgetRepository>();
        services.AddScoped<BudgetService>();
        services.AddScoped<DashboardService>();
        services.AddScoped<RecurringTransactionProcessor>();
        services.AddScoped<RecurringService>();
        services.AddScoped<AnalyticsRepository>();
        services.AddScoped<AnalyticsService>();
        services.AddScoped<ImportService>();
        services.AddScoped<Data.Seed.DemoDataSeeder>();
        return services;
    }

    public static IServiceCollection AddBackgroundJobs(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<BackgroundJobSettings>().Bind(configuration.GetSection(BackgroundJobSettings.Section));
        services.AddHttpClient<NbuRateClient>(c =>
        {
            c.BaseAddress = new Uri(configuration["ExchangeRates:NbuBaseUrl"] ?? "https://bank.gov.ua/");
            c.Timeout = TimeSpan.FromSeconds(20);
        });
        services.AddSingleton<ExchangeRateSyncService>();
        services.AddHostedService(sp => sp.GetRequiredService<ExchangeRateSyncService>());
        services.AddHostedService<RecurringTransactionService>();
        return services;
    }

    public static IServiceCollection AddAuth(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtSettings>().Bind(configuration.GetSection(JwtSettings.Section))
            .Validate(s => System.Text.Encoding.UTF8.GetByteCount(s.SigningKey) >= 32, "Jwt:SigningKey must be at least 32 bytes")
            .ValidateOnStart();
        services.AddOptions<RateLimitSettings>().Bind(configuration.GetSection(RateLimitSettings.Section));

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtSettings>>((options, jwt) =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Value.Issuer,
                    ValidAudience = jwt.Value.Audience,
                    IssuerSigningKey = AccessTokenService.CreateKey(jwt.Value.SigningKey),
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = "email",
                };
            });
        services.AddAuthorization();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, ct) =>
            {
                var problem = new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Title = "Забагато запитів",
                    Detail = "Забагато спроб. Спробуйте трохи пізніше.",
                };
                await context.HttpContext.Response.WriteAsJsonAsync(problem, (System.Text.Json.JsonSerializerOptions?)null, "application/problem+json", ct);
            };
            options.AddPolicy(RateLimitPolicies.Auth, httpContext =>
            {
                var settings = httpContext.RequestServices.GetRequiredService<IOptions<RateLimitSettings>>().Value;
                return RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = settings.AuthPermitLimit,
                        Window = TimeSpan.FromSeconds(settings.AuthWindowSeconds),
                        QueueLimit = 0,
                    });
            });
        });

        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddSingleton<AccessTokenService>();
        services.AddScoped<AuthService>();
        return services;
    }
}
