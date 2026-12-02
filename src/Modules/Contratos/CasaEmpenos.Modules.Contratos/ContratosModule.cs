using CasaEmpenos.Modules.Contratos.Features;
using CasaEmpenos.Modules.Contratos.Infrastructure;
using CasaEmpenos.Shared.Persistence;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CasaEmpenos.Modules.Contratos;

public static class ContratosModule
{
    public const string Schema = "contratos";

    public static IServiceCollection AddContratosModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<ContratosDbContext>(Schema);

        // Contratos publica eventos: necesita su procesador de outbox.
        services.AddOutboxProcessor<ContratosDbContext>();

        services.Configure<ContratosOptions>(configuration.GetSection("Contratos"));
        services.AddSingleton<TopesTasa>();
        services.AddHostedService<VencimientosJob>();
        services.AddValidatorsFromAssembly(typeof(ContratosModule).Assembly, includeInternalTypes: true);

        return services;
    }

    public static IEndpointRouteBuilder MapContratosEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/contratos")
            .WithTags("Contratos")
            .RequireAuthorization();

        ObtenerParametros.Map(group);
        ListarContratos.Map(group);
        ObtenerContrato.Map(group);
        CrearContrato.Map(group);
        RenovarContrato.Map(group);
        RescatarContrato.Map(group);
        RegistrarAvisoRemate.Map(group);

        return app;
    }
}
