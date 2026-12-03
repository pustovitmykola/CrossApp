using Core.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Api.Errors;

/// <summary>DomainException -> 409 Conflict (ProblemDetails). Інші винятки пропускає: вони дають 500 без деталей.</summary>
public sealed class DomainExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken ct)
    {
        if (exception is not DomainException) return false;

        httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Title = "Конфлікт із бізнес-правилом",
            Detail = exception.Message,
            Type = "https://tools.ietf.org/html/rfc9110#section-15.5.10"
        };
        await httpContext.Response.WriteAsJsonAsync(problem, (System.Text.Json.JsonSerializerOptions?)null,
            "application/problem+json", ct);
        return true;
    }
}