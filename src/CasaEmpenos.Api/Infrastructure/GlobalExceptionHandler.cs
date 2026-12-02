using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CasaEmpenos.Api.Infrastructure;

/// <summary>Convierte excepciones en ProblemDetails. Los errores de negocio no llegan acá: viajan como Result.</summary>
internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict,
                "Otra operación modificó este registro al mismo tiempo. Actualiza y vuelve a intentar."),
            BadHttpRequestException => (StatusCodes.Status400BadRequest, "Solicitud inválida"),
            _ => (StatusCodes.Status500InternalServerError, "Ocurrió un error inesperado"),
        };

        if (status >= 500)
        {
            logger.LogError(exception, "Error no controlado en {Path}", httpContext.Request.Path);
        }
        else
        {
            logger.LogWarning(exception, "Solicitud rechazada en {Path}", httpContext.Request.Path);
        }

        httpContext.Response.StatusCode = status;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails { Status = status, Title = title },
        });
    }
}
