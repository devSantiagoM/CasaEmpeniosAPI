using CasaEmpenos.Modules.Caja.Domain;
using CasaEmpenos.Modules.Caja.Infrastructure;
using CasaEmpenos.Shared.Auth;
using CasaEmpenos.Shared.Domain;
using CasaEmpenos.Shared.Http;
using CasaEmpenos.Shared.Time;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace CasaEmpenos.Modules.Caja.Features;

public sealed record MovimientoDto(
    Guid Id,
    DateTimeOffset RegistradoEn,
    TipoMovimiento Tipo,
    string Concepto,
    Moneda Moneda,
    decimal Monto,
    Guid? ContratoId,
    string Usuario);

public sealed record SaldoDto(Moneda Moneda, decimal Ingresos, decimal Egresos, decimal Saldo);

internal static class ListarMovimientos
{
    public sealed record Query(DateOnly? Desde, DateOnly? Hasta, Moneda? Moneda, Guid? ContratoId);

    public static void Map(IEndpointRouteBuilder group) =>
        group.MapGet("/movimientos", Handle)
            .WithName(nameof(ListarMovimientos))
            .WithSummary("Movimientos de caja (por defecto, los de hoy)")
            .Produces<List<MovimientoDto>>();

    private static async Task<IResult> Handle(
        [AsParameters] Query query,
        CajaDbContext db,
        ICalendario calendario,
        CancellationToken ct)
    {
        var movimientos = db.Movimientos.AsNoTracking();

        if (query.ContratoId is { } contratoId)
        {
            movimientos = movimientos.Where(m => m.ContratoId == contratoId);
        }
        else
        {
            var desde = calendario.InicioDelDia(query.Desde ?? calendario.Hoy());
            var hasta = calendario.InicioDelDia((query.Hasta ?? calendario.Hoy()).AddDays(1));
            movimientos = movimientos.Where(m => m.RegistradoEn >= desde && m.RegistradoEn < hasta);
        }

        if (query.Moneda is { } moneda)
        {
            movimientos = movimientos.Where(m => m.Moneda == moneda);
        }

        var items = await movimientos
            .OrderByDescending(m => m.RegistradoEn)
            .Take(500)
            .Select(m => new MovimientoDto(m.Id, m.RegistradoEn, m.Tipo, m.Concepto, m.Moneda, m.Monto, m.ContratoId, m.Usuario))
            .ToListAsync(ct);

        return TypedResults.Ok(items);
    }
}

internal static class ObtenerSaldo
{
    public static void Map(IEndpointRouteBuilder group) =>
        group.MapGet("/saldo", Handle)
            .WithName(nameof(ObtenerSaldo))
            .WithSummary("Saldo acumulado por moneda")
            .Produces<List<SaldoDto>>();

    private static async Task<IResult> Handle(CajaDbContext db, CancellationToken ct)
    {
        var saldos = await db.Movimientos
            .AsNoTracking()
            .GroupBy(m => m.Moneda)
            .Select(g => new
            {
                Moneda = g.Key,
                Ingresos = g.Sum(m => m.Tipo == TipoMovimiento.Ingreso ? m.Monto : 0m),
                Egresos = g.Sum(m => m.Tipo == TipoMovimiento.Egreso ? m.Monto : 0m),
            })
            .ToListAsync(ct);

        return TypedResults.Ok(saldos
            .OrderBy(s => s.Moneda)
            .Select(s => new SaldoDto(s.Moneda, s.Ingresos, s.Egresos, s.Ingresos - s.Egresos))
            .ToList());
    }
}

/// <summary>Fondo inicial, gastos y otros movimientos que no vienen de un contrato.</summary>
internal static class RegistrarMovimientoManual
{
    public sealed record Request(TipoMovimiento Tipo, string Concepto, Moneda Moneda, decimal Monto);

    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(r => r.Tipo).IsInEnum();
            RuleFor(r => r.Moneda).IsInEnum();
            RuleFor(r => r.Concepto).NotEmpty().MaximumLength(250);
            RuleFor(r => r.Monto).GreaterThan(0);
        }
    }

    public static void Map(IEndpointRouteBuilder group) =>
        group.MapPost("/movimientos", Handle)
            .WithValidation<Request>()
            .WithName(nameof(RegistrarMovimientoManual))
            .WithSummary("Registra un movimiento manual (fondo inicial, gastos...)")
            .Produces<MovimientoDto>(StatusCodes.Status201Created);

    private static async Task<IResult> Handle(
        Request request,
        CajaDbContext db,
        ICalendario calendario,
        IUsuarioActual usuario,
        CancellationToken ct)
    {
        var movimiento = MovimientoCaja.Registrar(
            request.Tipo, request.Concepto.Trim(), request.Moneda, request.Monto,
            contratoId: null, eventoOrigenId: null, usuario.Nombre, calendario.Ahora());

        db.Movimientos.Add(movimiento);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created(
            $"/api/v1/caja/movimientos/{movimiento.Id}",
            new MovimientoDto(movimiento.Id, movimiento.RegistradoEn, movimiento.Tipo, movimiento.Concepto,
                movimiento.Moneda, movimiento.Monto, movimiento.ContratoId, movimiento.Usuario));
    }
}
