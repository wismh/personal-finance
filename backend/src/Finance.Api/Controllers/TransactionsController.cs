using Finance.Api.Domain.Csv;
using Finance.Api.DTOs;
using Finance.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/transactions")]
public sealed class TransactionsController(TransactionService transactions, UserContextService userContext) : ControllerBase
{
    public const int MaxExportRows = 50_000;

    [HttpGet]
    public Task<PagedResult<TransactionDto>> List([FromQuery] TransactionQuery query, CancellationToken ct) =>
        transactions.ListAsync(query, ct);

    /// <summary>The filtered operations as CSV for Excel (UTF-8 with BOM, <c>;</c>-separated).</summary>
    [HttpGet("export")]
    [Produces("text/csv")]
    public async Task<IActionResult> Export([FromQuery] TransactionFilter filter, CancellationToken ct)
    {
        var rows = await transactions.ListAllAsync(filter, MaxExportRows, ct);
        var today = await userContext.TodayAsync(ct);
        return File(CsvTransactionWriter.Write(rows), "text/csv; charset=utf-8", $"transactions-{today:yyyy-MM-dd}.csv");
    }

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
