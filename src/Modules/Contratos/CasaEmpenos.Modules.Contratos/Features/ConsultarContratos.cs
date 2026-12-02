using CasaEmpenos.Modules.Contratos.Domain;
using CasaEmpenos.Modules.Contratos.Infrastructure;
using CasaEmpenos.Shared.Domain;
using CasaEmpenos.Shared.Http;
using CasaEmpenos.Shared.Results;
using CasaEmpenos.Shared.Time;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CasaEmpenos.Modules.Contratos.Features;

internal static class ObtenerContrato
{
    public static void Map(IEndpointRouteBuilder group) =>
        group.MapGet("/{id:guid}", Handle)
            .WithName(nameof(ObtenerContrato))
            .WithSummary("Detalle del contrato, con lo que el cliente debe pagar hoy")
            .Produces<ContratoDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(Guid id, ContratosDbContext db, ICalendario calendario, CancellationToken ct)
    {
        var contrato = await db.Contratos
            .AsNoTracking()
            .Include(c => c.Prendas)
            .SingleOrDefaultAsync(c => c.Id == id, ct);

        return contrato is null
            ? ContratoErrores.NoEncontrado(id).ToProblem()
            : TypedResults.Ok(ContratoDto.Desde(contrato, calendario.Hoy()));
    }
}

internal static class ListarContratos
{
    public sealed record Query(EstadoContrato? Estado, string? Q, int Pagina = 1, int Tamanio = 20);

    public static void Map(IEndpointRouteBuilder group) =>
        group.MapGet("/", Handle)
            .WithName(nameof(ListarContratos))
            .WithSummary("Lista contratos por estado, número, cédula o nombre")
            .Produces<Pagina<ContratoResumenDto>>();

    private static async Task<IResult> Handle(
        [AsParameters] Query query,
        ContratosDbContext db,
        ICalendario calendario,
        CancellationToken ct)
    {
        var pagina = Math.Max(1, query.Pagina);
        var tamanio = Math.Clamp(query.Tamanio, 1, 100);

        var contratos = db.Contratos.AsNoTracking();

        if (query.Estado is { } estado)
        {
            contratos = contratos.Where(c => c.Estado == estado);
        }

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var texto = query.Q.Trim();
            var cedula = new string(texto.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

            contratos = long.TryParse(texto, out var numero)
                ? contratos.Where(c => c.NumeroComprobante == numero || c.ClienteCedula == cedula)
                : contratos.Where(c => c.ClienteCedula == cedula || EF.Functions.ILike(c.ClienteNombre, $"%{texto}%"));
        }

        var total = await contratos.CountAsync(ct);
        var items = await contratos
            .Include(c => c.Prendas)
            .OrderByDescending(c => c.NumeroComprobante)
            .Skip((pagina - 1) * tamanio)
            .Take(tamanio)
            .ToListAsync(ct);

        var hoy = calendario.Hoy();
        return TypedResults.Ok(new Pagina<ContratoResumenDto>(
            items.Select(c => ContratoResumenDto.Desde(c, hoy)).ToList(), total, pagina, tamanio));
    }
}

internal static class ObtenerParametros
{
    public sealed record Response(
        Moneda Moneda,
        decimal TopeTasaEfectivaAnual,
        decimal TasaMensualMaxima,
        decimal TasaInteresMensual,
        decimal TasaConservacionMensual,
        decimal FactorPunitorio,
        int PlazoDias,
        decimal GastoTasacion,
        int DiasPorPeriodo,
        int DiasAntesDeRemate,
        decimal ConservacionMaximaSobreInteres,
        decimal PunitorioMaximoSobreMoratorio);

    public static void Map(IEndpointRouteBuilder group) =>
        group.MapGet("/parametros", Handle)
            .WithName(nameof(ObtenerParametros))
            .WithSummary("Condiciones por defecto y topes legales vigentes, para el formulario de alta")
            .Produces<Response>()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

    private static IResult Handle(
        Moneda moneda,
        TopesTasa topes,
        IOptions<ContratosOptions> options,
        ICalendario calendario)
    {
        var tope = topes.Vigente(moneda, calendario.Hoy());
        if (tope.IsFailure)
        {
            return tope.Error!.ToProblem();
        }

        var defecto = options.Value.CondicionesPorDefecto;

        return TypedResults.Ok(new Response(
            moneda,
            tope.Value,
            ReglasLegales.TasaMensualEquivalente(tope.Value),
            defecto.TasaInteresMensual,
            defecto.TasaConservacionMensual,
            defecto.FactorPunitorio,
            defecto.PlazoDias,
            moneda == Moneda.PYG ? defecto.GastoTasacionPyg : defecto.GastoTasacionUsd,
            ReglasLegales.DiasPorPeriodo,
            ReglasLegales.DiasAntesDeRemate,
            ReglasLegales.ConservacionMaximaSobreInteres,
            ReglasLegales.PunitorioMaximoSobreMoratorio));
    }
}
