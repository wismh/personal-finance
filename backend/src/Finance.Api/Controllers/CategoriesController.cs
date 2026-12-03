using Finance.Api.DTOs;
using Finance.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/categories")]
public sealed class CategoriesController(CategoryService categories) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<CategoryDto>> List([FromQuery] bool includeArchived, CancellationToken ct) =>
        categories.ListAsync(includeArchived, ct);

    [HttpPost]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CategoryDto>> Create(CreateCategoryRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await categories.CreateAsync(request, ct));

    [HttpPut("{id:guid}")]
    public Task<CategoryDto> Update(Guid id, UpdateCategoryRequest request, CancellationToken ct) =>
        categories.UpdateAsync(id, request, ct);

    /// <summary>Deletes an unused category, or archives it, or moves its transactions to <paramref name="moveTo"/> first.</summary>
    [HttpDelete("{id:guid}")]
    public Task<DeleteCategoryResult> Delete(Guid id, [FromQuery] Guid? moveTo, CancellationToken ct) =>
        categories.DeleteAsync(id, moveTo, ct);
}
