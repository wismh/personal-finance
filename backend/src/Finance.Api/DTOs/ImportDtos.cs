using Finance.Api.Domain.Csv;
using Finance.Api.Entities;

namespace Finance.Api.DTOs;

/// <summary>Multipart form of <c>POST /api/import/preview</c>. Column indexes are zero-based; omitted = detect from the header.</summary>
public sealed class ImportPreviewForm
{
    public IFormFile? File { get; set; }
    public Guid AccountId { get; set; }
    public int? DateColumn { get; set; }
    public int? AmountColumn { get; set; }
    public int? DescriptionColumn { get; set; }
    public int? CategoryColumn { get; set; }
    public int? TypeColumn { get; set; }
    public Guid? DefaultExpenseCategoryId { get; set; }
    public Guid? DefaultIncomeCategoryId { get; set; }
}

public sealed record ImportPreviewRowDto(
    int RowNumber,
    DateOnly? Date,
    TransactionType? Type,
    decimal? Amount,
    string? Description,
    Guid? CategoryId,
    IReadOnlyList<string> Errors,
    bool IsDuplicate);

public sealed record ImportPreviewDto(
    IReadOnlyList<string> Headers,
    string Delimiter,
    CsvColumnMapping Mapping,
    bool MappingComplete,
    int TotalRows,
    int ValidRows,
    int DuplicateRows,
    IReadOnlyList<ImportPreviewRowDto> Rows);

public sealed record ImportRowRequest(int RowNumber, DateOnly Date, TransactionType Type, decimal Amount, Guid CategoryId, string? Description);

public sealed record ImportCommitRequest(Guid AccountId, IReadOnlyList<ImportRowRequest> Rows);

public sealed record ImportCommitResult(int Imported);
