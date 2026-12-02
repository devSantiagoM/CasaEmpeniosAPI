using CasaEmpenos.Modules.Clientes.Contracts;
using CasaEmpenos.Modules.Clientes.Features;
using CasaEmpenos.Modules.Clientes.Infrastructure;
using CasaEmpenos.Shared.Persistence;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace CasaEmpenos.Modules.Clientes;

public static class ClientesModule
{
    public const string Schema = "clientes";

    public static IServiceCollection AddClientesModule(this IServiceCollection services)
    {
        services.AddModuleDbContext<ClientesDbContext>(Schema);
        services.AddScoped<IClientesApi, ClientesApi>();
        services.AddScoped<IModuleSeeder, ClientesSeeder>();
        services.AddValidatorsFromAssembly(typeof(ClientesModule).Assembly, includeInternalTypes: true);
        return services;
    }

    public static IEndpointRouteBuilder MapClientesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/clientes")
            .WithTags("Clientes")
            .RequireAuthorization();

        RegistrarCliente.Map(group);
        ObtenerCliente.Map(group);
        BuscarClientes.Map(group);

        return app;
    }
}
