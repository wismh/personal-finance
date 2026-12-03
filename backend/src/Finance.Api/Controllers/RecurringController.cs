using Finance.Api.DTOs;
using Finance.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/recurring")]
public sealed class RecurringController(RecurringService recurring) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<RecurringTemplateDto>> List(CancellationToken ct) => recurring.ListAsync(ct);

    [HttpPost]
    [ProducesResponseType<RecurringTemplateDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<RecurringTemplateDto>> Create(CreateRecurringRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await recurring.CreateAsync(request, ct));

    [HttpPut("{id:guid}")]
    public Task<RecurringTemplateDto> Update(Guid id, UpdateRecurringRequest request, CancellationToken ct) => recurring.UpdateAsync(id, request, ct);

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await recurring.DeleteAsync(id, ct);
        return NoContent();
    }

    /// <summary>Books the current user's due occurrences now instead of waiting for the hourly job.</summary>
    [HttpPost("run")]
    public Task<RunRecurringResult> Run(CancellationToken ct) => recurring.RunNowAsync(ct);
}
