using CasaEmpenos.Shared.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CasaEmpenos.Shared.Persistence;

/// <summary>Permite al host migrar la base de cada módulo sin conocer su DbContext (que es interno).</summary>
public interface IModuleDatabase
{
    string Name { get; }
    Task MigrateAsync(CancellationToken ct);
}

/// <summary>Carga de datos de demostración de un módulo (usuarios, clientes, artículos en venta...).</summary>
public interface IModuleSeeder
{
    Task SeedAsync(CancellationToken ct);
}

internal sealed class ModuleDatabase<TContext>(TContext context) : IModuleDatabase
    where TContext : DbContext
{
    public string Name => typeof(TContext).Name;

    public async Task MigrateAsync(CancellationToken ct)
    {
        if (context.Database.GetMigrations().Any())
        {
            await context.Database.MigrateAsync(ct);
            return;
        }

        // Todavía no se generaron migraciones para este módulo (ver scripts/migraciones.sh):
        // se crean la base (si falta) y las tablas desde el modelo para que el primer arranque funcione.
        var creator = context.GetService<IRelationalDatabaseCreator>();
        if (!await creator.ExistsAsync(ct))
        {
            await creator.CreateAsync(ct);
        }

        var schema = context.Model.GetDefaultSchema() ?? "public";
        var tablas = await context.Database
            .SqlQueryRaw<int>(
                "SELECT COUNT(*)::int AS \"Value\" FROM information_schema.tables WHERE table_schema = {0}",
                schema)
            .ToListAsync(ct);

        if (tablas.Single() == 0)
        {
            await creator.CreateTablesAsync(ct);
        }
    }
}

public static class ModuleDatabaseExtensions
{
    public const string ConnectionStringName = "Database";

    /// <summary>
    /// Registra el DbContext de un módulo: su propio esquema, su propia tabla de historial de migraciones
    /// y el interceptor que escribe el outbox.
    /// </summary>
    public static IServiceCollection AddModuleDbContext<TContext>(this IServiceCollection services, string schema)
        where TContext : DbContext
    {
        services.AddDbContext<TContext>((serviceProvider, options) =>
        {
            var connectionString = serviceProvider.GetRequiredService<IConfiguration>()
                .GetConnectionString(ConnectionStringName)
                ?? throw new InvalidOperationException(
                    $"Falta la cadena de conexión 'ConnectionStrings:{ConnectionStringName}'. " +
                    "Con dotnet run, defínela con dotnet user-secrets; con Docker, en el archivo .env (ver README).");

            options
                .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", schema))
                .AddInterceptors(serviceProvider.GetRequiredService<InsertOutboxMessagesInterceptor>());
        });

        services.AddScoped<IModuleDatabase, ModuleDatabase<TContext>>();
        return services;
    }

    /// <summary>Solo para los módulos que publican eventos.</summary>
    public static IServiceCollection AddOutboxProcessor<TContext>(this IServiceCollection services)
        where TContext : DbContext
    {
        services.AddHostedService<OutboxProcessor<TContext>>();
        return services;
    }
}
