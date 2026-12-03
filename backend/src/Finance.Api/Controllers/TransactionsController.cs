using Finance.Api.DTOs;
using Finance.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/transactions")]
public sealed class TransactionsController(TransactionService transactions) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<TransactionDto>> List([FromQuery] TransactionQuery query, CancellationToken ct) =>
        transactions.ListAsync(query, ct);

    [HttpGet("{id:guid}")]
    public Task<TransactionDto> Get(Guid id, CancellationToken ct) => transactions.GetAsync(id, ct);

    [HttpPost]
    [ProducesResponseType<SaveTransactionResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<SaveTransactionResponse>> Create(SaveTransactionRequest request, CancellationToken ct)
    {
        var result = await transactions.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = result.Transaction.Id }, result);
    }

    [HttpPut("{id:guid}")]
    public Task<SaveTransactionResponse> Update(Guid id, SaveTransactionRequest request, CancellationToken ct) =>
        transactions.UpdateAsync(id, request, ct);

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await transactions.DeleteAsync(id, ct);
        return NoContent();
    }
}
