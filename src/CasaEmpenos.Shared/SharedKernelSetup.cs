using System.Reflection;
using CasaEmpenos.Shared.Events;
using CasaEmpenos.Shared.Outbox;
using CasaEmpenos.Shared.Time;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CasaEmpenos.Shared;

public static class SharedKernelSetup
{
    public static IServiceCollection AddSharedKernel(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.Configure<OutboxOptions>(configuration.GetSection("Outbox"));
        services.Configure<CalendarioOptions>(configuration.GetSection("Calendario"));

        services.AddSingleton<ICalendario, Calendario>();
        services.AddSingleton<InsertOutboxMessagesInterceptor>();
        services.AddScoped<IEventBus, InProcessEventBus>();

        return services;
    }

    /// <summary>Registra todos los <see cref="IIntegrationEventHandler{TEvent}"/> de un ensamblado.</summary>
    public static IServiceCollection AddIntegrationEventHandlers(this IServiceCollection services, Assembly assembly)
    {
        var handlerInterface = typeof(IIntegrationEventHandler<>);

        var registros = assembly.GetTypes()
            .Where(type => type is { IsAbstract: false, IsInterface: false })
            .SelectMany(type => type.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == handlerInterface)
                .Select(i => (Servicio: i, Implementacion: type)));

        foreach (var (servicio, implementacion) in registros)
        {
            services.AddScoped(servicio, implementacion);
        }

        return services;
    }
}
