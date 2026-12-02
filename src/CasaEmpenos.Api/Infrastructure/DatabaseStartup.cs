using CasaEmpenos.Shared.Persistence;
using Npgsql;

namespace CasaEmpenos.Api.Infrastructure;

internal static class DatabaseStartup
{
    /// <summary>Aplica las migraciones de cada módulo (cada uno en su esquema) y, si se pide, carga datos de demo.</summary>
    public static async Task PrepareDatabaseAsync(this WebApplication app)
    {
        var configuration = app.Configuration;
        await using var scope = app.Services.CreateAsyncScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseStartup");

        try
        {
            if (configuration.GetValue("Database:MigrarAlIniciar", false))
            {
                foreach (var database in scope.ServiceProvider.GetServices<IModuleDatabase>())
                {
                    logger.LogInformation("Aplicando migraciones de {Modulo}", database.Name);
                    await database.MigrateAsync(app.Lifetime.ApplicationStopping);
                }
            }

            if (configuration.GetValue("Seed:DatosDemo", false))
            {
                foreach (var seeder in scope.ServiceProvider.GetServices<IModuleSeeder>())
                {
                    await seeder.SeedAsync(app.Lifetime.ApplicationStopping);
                }
            }
        }
        catch (Exception ex) when (EsErrorDeConexion(ex))
        {
            logger.LogCritical(
                "No se pudo conectar a PostgreSQL en {Servidor}. ¿Está corriendo? " +
                "Con Docker: abre Docker Desktop y ejecuta 'docker compose up db -d'. " +
                "Si usas dotnet run, revisa la cadena de conexión en dotnet user-secrets (ver README).",
                DescribirServidor(configuration));
            throw;
        }
    }

    private static string DescribirServidor(IConfiguration configuration)
    {
        try
        {
            var builder = new NpgsqlConnectionStringBuilder(
                configuration.GetConnectionString(ModuleDatabaseExtensions.ConnectionStringName));
            return $"{builder.Host}:{builder.Port}";
        }
        catch (ArgumentException)
        {
            return "(cadena de conexión inválida)";
        }
    }

    private static bool EsErrorDeConexion(Exception ex)
    {
        for (Exception? actual = ex; actual is not null; actual = actual.InnerException)
        {
            // PostgresException son errores que devuelve el servidor (SQL, permisos): esos no son de conexión.
            if (actual is System.Net.Sockets.SocketException ||
                (actual is NpgsqlException && actual is not PostgresException))
            {
                return true;
            }
        }

        return false;
    }
}
