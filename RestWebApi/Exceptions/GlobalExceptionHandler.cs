using Application.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;

namespace RestWebApi.Exceptions;

public class GlobalExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        IResult result = exception switch
        {
            ValidationException validation => Results.ValidationProblem(validation.Errors
                .GroupBy(e => e.PropertyName).ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())),
            RequestException request => Results.Problem(statusCode: request.Status, detail: request.Message),
            _ => Results.Problem(statusCode: 500, detail: "An unexpected error occurred.")
        };
        await result.ExecuteAsync(context);
        return true;
    }
}
