using Finance.Api.DTOs;
using Finance.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/budgets")]
public sealed class BudgetsController(BudgetService budgets) : ControllerBase
{
    /// <summary>Open budgets with spending for a month ("YYYY-MM", default: current month in the user's time zone).</summary>
    [HttpGet]
    public Task<BudgetsResponse> List([FromQuery] string? month, CancellationToken ct) => budgets.ListAsync(month, ct);

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateBudgetRequest request, CancellationToken ct)
    {
        var id = await budgets.CreateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, new { id });
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateBudgetRequest request, CancellationToken ct)
    {
        await budgets.UpdateAsync(id, request, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await budgets.DeleteAsync(id, ct);
        return NoContent();
    }
}
