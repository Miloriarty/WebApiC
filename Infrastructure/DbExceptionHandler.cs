using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace WebApi.Infrastructure;

public class DbExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var detail = exception switch
        {
            DbUpdateConcurrencyException => "The data was changed by another request. Please try again.",
            DbUpdateException => "The operation violates a database constraint: the value must be unique " +
                                 "or the record is referenced by other data.",
            _ => null
        };
        if (detail is null) return false;

        context.Response.StatusCode = StatusCodes.Status409Conflict;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Data conflict",
                Detail = detail
            }
        });
    }
}
