namespace Finance.Api.Common;

/// <summary>Base for errors that map to a ProblemDetails response with a user-facing message.</summary>
public abstract class AppException(int statusCode, string title, string? detail = null) : Exception(detail ?? title)
{
    public int StatusCode { get; } = statusCode;
    public string Title { get; } = title;
    public string? Detail { get; } = detail;
}

public sealed class NotFoundException(string detail) : AppException(StatusCodes.Status404NotFound, "Не знайдено", detail);

public sealed class ConflictException(string detail) : AppException(StatusCodes.Status409Conflict, "Конфлікт", detail);

public sealed class UnauthorizedException(string detail) : AppException(StatusCodes.Status401Unauthorized, "Потрібна автентифікація", detail);

/// <summary>Business-rule validation failure, reported like a FluentValidation error (400 with an errors map).</summary>
public sealed class BusinessValidationException(IDictionary<string, string[]> errors)
    : AppException(StatusCodes.Status400BadRequest, "Помилка валідації", errors.Values.SelectMany(v => v).FirstOrDefault())
{
    public IDictionary<string, string[]> Errors { get; } = errors;

    public BusinessValidationException(string field, string message) : this(new Dictionary<string, string[]> { [field] = [message] })
    {
    }
}
