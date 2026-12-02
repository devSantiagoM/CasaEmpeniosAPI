using CasaEmpenos.Modules.Clientes.Contracts;
using CasaEmpenos.Modules.Contratos.Domain;
using CasaEmpenos.Modules.Contratos.Infrastructure;
using CasaEmpenos.Shared.Auth;
using CasaEmpenos.Shared.Domain;
using CasaEmpenos.Shared.Http;
using CasaEmpenos.Shared.Time;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CasaEmpenos.Modules.Contratos.Features;

internal static class CrearContrato
{
    public sealed record PrendaRequest(
        string Descripcion,
        CategoriaPrenda Categoria,
        decimal ValorTasacion,
        Dictionary<string, string>? Atributos);

    public sealed record Request(
        Guid ClienteId,
        Moneda Moneda,
        decimal Capital,
        int PlazoDias,
        decimal TasaInteresMensual,
        decimal TasaConservacionMensual,
        decimal GastoTasacion,
        decimal FactorPunitorio,
        List<PrendaRequest> Prendas);

    public sealed record Response(Guid Id, long NumeroComprobante);

    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(r => r.ClienteId).NotEmpty();
            RuleFor(r => r.Moneda).IsInEnum();
            RuleFor(r => r.Capital).GreaterThan(0);
            RuleFor(r => r.PlazoDias).GreaterThanOrEqualTo(ReglasLegales.DiasPorPeriodo);
            RuleFor(r => r.TasaInteresMensual).GreaterThan(0).LessThan(1);
            RuleFor(r => r.TasaConservacionMensual).GreaterThanOrEqualTo(0).LessThan(1);
            RuleFor(r => r.FactorPunitorio).InclusiveBetween(0, 1);
            RuleFor(r => r.GastoTasacion).GreaterThanOrEqualTo(0);
            RuleFor(r => r.Prendas).NotEmpty();
            RuleForEach(r => r.Prendas).ChildRules(prenda =>
            {
                prenda.RuleFor(p => p.Descripcion).NotEmpty().MaximumLength(500);
                prenda.RuleFor(p => p.Categoria).IsInEnum();
                prenda.RuleFor(p => p.ValorTasacion).GreaterThan(0);
            });
        }
    }

    public static void Map(IEndpointRouteBuilder group) =>
        group.MapPost("/", Handle)
            .WithValidation<Request>()
            .RequireAuthorization(Politicas.Tasar)
            .WithName(nameof(CrearContrato))
            .WithSummary("Abre un contrato de empeño")
            .Produces<Response>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

    private static async Task<IResult> Handle(
        Request request,
        ContratosDbContext db,
        IClientesApi clientes,
        TopesTasa topes,
        ICalendario calendario,
        IUsuarioActual usuario,
        CancellationToken ct)
    {
        var cliente = await clientes.ObtenerAsync(request.ClienteId, ct);
        if (cliente is null)
        {
            return ContratoErrores.ClienteNoEncontrado(request.ClienteId).ToProblem();
        }

        var hoy = calendario.Hoy();
        var tope = topes.Vigente(request.Moneda, hoy);
        if (tope.IsFailure)
        {
            return tope.Error!.ToProblem();
        }

        var solicitud = SolicitudContrato.Validar(
            new DatosCliente(cliente.Id, cliente.NombreCompleto, cliente.Cedula, cliente.CedulaFechaExpedicion, cliente.Domicilio),
            request.Moneda,
            request.Capital,
            new CondicionesFinancieras(
                request.TasaInteresMensual,
                request.TasaConservacionMensual,
                request.GastoTasacion,
                request.FactorPunitorio,
                request.PlazoDias),
            request.Prendas
                .Select(p => new NuevaPrenda(p.Descripcion, p.Categoria, p.ValorTasacion, p.Atributos))
                .ToList(),
            tope.Value);

        if (solicitud.IsFailure)
        {
            return solicitud.Error!.ToProblem();
        }

        // Número, contrato y mensaje de outbox se confirman juntos.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var numero = await db.SiguienteNumeroComprobanteAsync(ct);
        var contrato = Contrato.Abrir(numero, solicitud.Value, hoy, calendario.Ahora(), usuario.Nombre);

        db.Contratos.Add(contrato);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return TypedResults.Created(
            $"/api/v1/contratos/{contrato.Id}",
            new Response(contrato.Id, contrato.NumeroComprobante));
    }
}
