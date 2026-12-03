using Finance.Api.Auth;
using Finance.Api.Common;
using Finance.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Finance.Api.Services;

/// <summary>Per-request access to the current user's settings (base currency, time zone).</summary>
public sealed class UserContextService(AppDbContext db, ICurrentUser currentUser, TimeProvider time)
{
    private (string BaseCurrency, string TimeZone)? _settings;

    public async Task<(string BaseCurrency, string TimeZone)> SettingsAsync(CancellationToken ct)
    {
        _settings ??= await db.UserSettings.AsNoTracking()
            .Where(s => s.UserId == currentUser.UserId)
            .Select(s => new ValueTuple<string, string>(s.BaseCurrency, s.TimeZone))
            .SingleAsync(ct);
        return _settings.Value;
    }

    public async Task<DateOnly> TodayAsync(CancellationToken ct) => TimeZones.Today(time, (await SettingsAsync(ct)).TimeZone);

    /// <summary>"YYYY-MM" from the query, or the current month in the user's time zone.</summary>
    public async Task<(int Year, int Month)> ResolveMonthAsync(string? month, CancellationToken ct)
    {
        if (month is null)
        {
            var today = await TodayAsync(ct);
            return (today.Year, today.Month);
        }
        if (!Domain.BudgetProgress.TryParseMonth(month, out var parsed))
            throw new BusinessValidationException("month", "Місяць у форматі РРРР-ММ");
        return parsed;
    }
}
