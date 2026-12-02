using CasaEmpenos.Shared.Results;
using Microsoft.AspNetCore.Http;

namespace CasaEmpenos.Shared.Http;

public static class ResultHttpExtensions
{
    /// <summary>Traduce un error de negocio a ProblemDetails (RFC 9457).</summary>
    public static IResult ToProblem(this Error error)
    {
        var (status, title) = error.Type switch
        {
            ErrorType.Validation => (StatusCodes.Status400BadRequest, "Datos inválidos"),
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "No encontrado"),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, "Conflicto"),
            ErrorType.BusinessRule => (StatusCodes.Status422UnprocessableEntity, "Regla de negocio"),
            _ => (StatusCodes.Status500InternalServerError, "Error"),
        };

        return TypedResults.Problem(
            detail: error.Message,
            statusCode: status,
            title: title,
            extensions: new Dictionary<string, object?> { ["code"] = error.Code });
    }
}
