using Finance.Api.DTOs;
using Finance.Api.Repositories;
using Finance.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Api.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public sealed class DashboardController(DashboardService dashboard, ExchangeRateRepository rates, UserContextService userContext) : ControllerBase
{
    [HttpGet("dashboard")]
    public Task<DashboardDto> Get([FromQuery] string? month, CancellationToken ct) => dashboard.GetAsync(month, ct);

    /// <summary>Latest known NBU rate of each currency against UAH.</summary>
    [HttpGet("exchange-rates")]
    public async Task<IReadOnlyList<ExchangeRateDto>> Rates([FromQuery] DateOnly? date, CancellationToken ct)
    {
        var day = date ?? await userContext.TodayAsync(ct);
        var list = await rates.LatestAsync(day, ct);
        return list.Select(r => new ExchangeRateDto(r.FromCurrency, r.Rate, r.Date, r.Source)).OrderBy(r => r.Currency).ToList();
    }
}
