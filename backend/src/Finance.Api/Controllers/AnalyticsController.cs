using Finance.Api.DTOs;
using Finance.Api.Entities;
using Finance.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Api.Controllers;

/// <summary>Reports in the user's base currency. Transfers are excluded; <c>from</c>/<c>to</c> are inclusive, default: current month.</summary>
[ApiController]
[Authorize]
[Route("api/analytics")]
public sealed class AnalyticsController(AnalyticsService analytics) : ControllerBase
{
    [HttpGet("summary")]
    public Task<AnalyticsSummaryDto> Summary([FromQuery] AnalyticsQuery query, CancellationToken ct) => analytics.SummaryAsync(query, ct);

    [HttpGet("categories")]
    public Task<IReadOnlyList<CategoryBreakdownDto>> Categories([FromQuery] AnalyticsQuery query, CancellationToken ct,
        [FromQuery] TransactionType type = TransactionType.Expense) => analytics.CategoriesAsync(query, type, ct);

    [HttpGet("timeseries")]
    public Task<TimeseriesDto> Timeseries([FromQuery] AnalyticsQuery query, CancellationToken ct,
        [FromQuery] Granularity granularity = Granularity.Month) => analytics.TimeseriesAsync(query, granularity, ct);

    [HttpGet("top-expenses")]
    public Task<IReadOnlyList<TopExpenseDto>> TopExpenses([FromQuery] AnalyticsQuery query, CancellationToken ct,
        [FromQuery] int limit = 5) => analytics.TopExpensesAsync(query, limit, ct);
}
