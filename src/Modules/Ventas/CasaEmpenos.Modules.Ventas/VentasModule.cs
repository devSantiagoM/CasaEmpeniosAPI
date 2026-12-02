using CasaEmpenos.Modules.Ventas.Features;
using CasaEmpenos.Modules.Ventas.Infrastructure;
using CasaEmpenos.Shared.Auth;
using CasaEmpenos.Shared.Persistence;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace CasaEmpenos.Modules.Ventas;

public static class VentasModule
{
    public const string Schema = "ventas";

    public static IServiceCollection AddVentasModule(this IServiceCollection services)
    {
        services.AddModuleDbContext<VentasDbContext>(Schema);
        services.AddScoped<IModuleSeeder, VentasSeeder>();
        services.AddValidatorsFromAssembly(typeof(VentasModule).Assembly, includeInternalTypes: true);
        return services;
    }

    public static IEndpointRouteBuilder MapVentasEndpoints(this IEndpointRouteBuilder app)
    {
        // Sistema de uso interno: todo el módulo requiere sesión; publicar, además, rol Admin.
        var group = app.MapGroup("/api/v1/ventas")
            .WithTags("Ventas")
            .RequireAuthorization();

        ListarArticulos.Map(group);
        PublicarArticulo.Map(group);

        return app;
    }
}
