using Finance.Api.DTOs;
using Finance.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/import")]
public sealed class ImportController(ImportService import) : ControllerBase
{
    private const long FormLimit = ImportService.MaxFileBytes + 64 * 1024;

    /// <summary>Parses a CSV file and returns the rows with errors and duplicate flags. Nothing is saved.</summary>
    [HttpPost("preview")]
    [RequestSizeLimit(FormLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = FormLimit)]
    public Task<ImportPreviewDto> Preview([FromForm] ImportPreviewForm form, CancellationToken ct) => import.PreviewAsync(form, ct);

    /// <summary>Imports the confirmed rows into the account in one database transaction.</summary>
    [HttpPost("commit")]
    [RequestSizeLimit(16 * 1024 * 1024)]
    public Task<ImportCommitResult> Commit(ImportCommitRequest request, CancellationToken ct) => import.CommitAsync(request, ct);
}
