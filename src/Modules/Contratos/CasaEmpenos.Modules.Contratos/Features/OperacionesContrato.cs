using CasaEmpenos.Modules.Contratos.Domain;
using CasaEmpenos.Modules.Contratos.Infrastructure;
using CasaEmpenos.Shared.Auth;
using CasaEmpenos.Shared.Http;
using CasaEmpenos.Shared.Time;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace CasaEmpenos.Modules.Contratos.Features;

/// <summary>Pago de intereses y cargos; el contrato sigue con un nuevo vencimiento.</summary>
internal static class RenovarContrato
{
    public static void Map(IEndpointRouteBuilder group) =>
        group.MapPost("/{id:guid}/renovacion", Handle)
            .RequireAuthorization(Politicas.OperarCaja)
            .WithName(nameof(RenovarContrato))
            .WithSummary("Renueva el contrato cobrando intereses y cargos")
            .Produces<OperacionContratoResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

    private static async Task<IResult> Handle(
        Guid id,
        ContratosDbContext db,
        ICalendario calendario,
        IUsuarioActual usuario,
        CancellationToken ct)
    {
        var contrato = await db.Contratos.SingleOrDefaultAsync(c => c.Id == id, ct);
        if (contrato is null)
        {
            return ContratoErrores.NoEncontrado(id).ToProblem();
        }

        var resultado = contrato.Renovar(calendario.Hoy(), usuario.Nombre);
        if (resultado.IsFailure)
        {
            return resultado.Error!.ToProblem();
        }

        // Guarda el contrato y el evento ContratoRenovado en el outbox, en la misma transacción.
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(new OperacionContratoResponse(
            contrato.Id, contrato.NumeroComprobante, contrato.Estado, contrato.VencimientoActual,
            resultado.Value, resultado.Value.InteresesYCargos));
    }
}

/// <summary>Pago total: el cliente retira su prenda.</summary>
internal static class RescatarContrato
{
    public static void Map(IEndpointRouteBuilder group) =>
        group.MapPost("/{id:guid}/rescate", Handle)
            .RequireAuthorization(Politicas.OperarCaja)
            .WithName(nameof(RescatarContrato))
            .WithSummary("Rescata la prenda cobrando capital, intereses y cargos")
            .Produces<OperacionContratoResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

    private static async Task<IResult> Handle(
        Guid id,
        ContratosDbContext db,
        ICalendario calendario,
        IUsuarioActual usuario,
        CancellationToken ct)
    {
        var contrato = await db.Contratos.SingleOrDefaultAsync(c => c.Id == id, ct);
        if (contrato is null)
        {
            return ContratoErrores.NoEncontrado(id).ToProblem();
        }

        var resultado = contrato.Rescatar(calendario.Hoy(), usuario.Nombre);
        if (resultado.IsFailure)
        {
            return resultado.Error!.ToProblem();
        }

        // Guarda el contrato y el evento ContratoRescatado en el outbox, en la misma transacción.
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(new OperacionContratoResponse(
            contrato.Id, contrato.NumeroComprobante, contrato.Estado, contrato.VencimientoActual,
            resultado.Value, resultado.Value.TotalRescate));
    }
}

/// <summary>Registra la publicación del aviso de remate (Ley 2283/03, art. 9).</summary>
internal static class RegistrarAvisoRemate
{
    public sealed record Request(DateOnly FechaPublicacion);

    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator() => RuleFor(r => r.FechaPublicacion).NotEmpty();
    }

    public static void Map(IEndpointRouteBuilder group) =>
        group.MapPost("/{id:guid}/aviso-remate", Handle)
            .WithValidation<Request>()
            .RequireAuthorization(Politicas.Administrar)
            .WithName(nameof(RegistrarAvisoRemate))
            .WithSummary("Registra la publicación del aviso de remate; desde ahí no se puede rescatar")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

    private static async Task<IResult> Handle(
        Guid id,
        Request request,
        ContratosDbContext db,
        ICalendario calendario,
        CancellationToken ct)
    {
        var contrato = await db.Contratos.SingleOrDefaultAsync(c => c.Id == id, ct);
        if (contrato is null)
        {
            return ContratoErrores.NoEncontrado(id).ToProblem();
        }

        var resultado = contrato.RegistrarAvisoRemate(request.FechaPublicacion, calendario.Hoy());
        if (resultado.IsFailure)
        {
            return resultado.Error!.ToProblem();
        }

        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
