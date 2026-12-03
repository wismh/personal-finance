using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Api.Common;

/// <summary>Turns <see cref="AppException"/> into RFC 9457 ProblemDetails; anything else falls through to a generic 500.</summary>
public sealed class AppExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not AppException app)
            return false;

        ProblemDetails problem = app is BusinessValidationException validation
            ? new ValidationProblemDetails(validation.Errors) { Detail = validation.Detail }
            : new ProblemDetails { Detail = app.Detail };
        problem.Status = app.StatusCode;
        problem.Title = app.Title;

        context.Response.StatusCode = app.StatusCode;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem,
            Exception = exception,
        });
    }
}
