using CasaEmpenos.Modules.Caja.Domain;
using CasaEmpenos.Modules.Caja.Features;
using CasaEmpenos.Modules.Caja.Infrastructure;
using CasaEmpenos.Shared;
using CasaEmpenos.Shared.Auth;
using CasaEmpenos.Shared.Domain;
using CasaEmpenos.Shared.Persistence;
using CasaEmpenos.Shared.Time;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CasaEmpenos.Modules.Caja;

public static class CajaModule
{
    public const string Schema = "caja";

    public static IServiceCollection AddCajaModule(this IServiceCollection services)
    {
        services.AddModuleDbContext<CajaDbContext>(Schema);
        services.AddIntegrationEventHandlers(typeof(CajaModule).Assembly);
        services.AddScoped<IModuleSeeder, CajaSeeder>();
        services.AddValidatorsFromAssembly(typeof(CajaModule).Assembly, includeInternalTypes: true);
        return services;
    }

    public static IEndpointRouteBuilder MapCajaEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/caja")
            .WithTags("Caja")
            .RequireAuthorization(Politicas.OperarCaja);

        ListarMovimientos.Map(group);
        ObtenerSaldo.Map(group);
        RegistrarMovimientoManual.Map(group);

        return app;
    }
}

/// <summary>Fondo inicial para la demo.</summary>
internal sealed class CajaSeeder(CajaDbContext db, ICalendario calendario) : IModuleSeeder
{
    public async Task SeedAsync(CancellationToken ct)
    {
        if (await db.Movimientos.AnyAsync(ct))
        {
            return;
        }

        db.Movimientos.Add(MovimientoCaja.Registrar(
            TipoMovimiento.Ingreso, "Fondo inicial de caja", Moneda.PYG, 50_000_000m,
            contratoId: null, eventoOrigenId: null, "seed", calendario.Ahora()));
        db.Movimientos.Add(MovimientoCaja.Registrar(
            TipoMovimiento.Ingreso, "Fondo inicial de caja", Moneda.USD, 5_000m,
            contratoId: null, eventoOrigenId: null, "seed", calendario.Ahora()));

        await db.SaveChangesAsync(ct);
    }
}
