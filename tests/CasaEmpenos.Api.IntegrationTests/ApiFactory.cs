using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace CasaEmpenos.Api.IntegrationTests;

/// <summary>Levanta la API completa contra una base PostgreSQL de pruebas que se recrea en cada corrida.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>Contraseña distinta en cada corrida: cumple la política de Identity y no vive en el código.</summary>
    public static readonly string PasswordDemo = $"Test-{Guid.NewGuid():N}-Aa1!";

    /// <summary>
    /// Base de pruebas (se borra y se recrea en cada corrida). En CI la define el workflow;
    /// en local, por ejemplo: $env:TEST_DATABASE = "Host=localhost;Port=5432;Database=casa_empenos_tests;Username=postgres;Password=..."
    /// </summary>
    private readonly string _connectionString =
        Environment.GetEnvironmentVariable("TEST_DATABASE")
        ?? throw new InvalidOperationException(
            "Define la variable de entorno TEST_DATABASE con la cadena de conexión de la base de pruebas (ver README).");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Database", _connectionString);
        builder.UseSetting("Database:MigrarAlIniciar", "true");
        builder.UseSetting("Seed:DatosDemo", "true");
        builder.UseSetting("Seed:PasswordDemo", PasswordDemo);
        builder.UseSetting("Outbox:Interval", "00:00:00.200");
    }

    public async Task<HttpClient> LoginAsync(string email)
    {
        // https: la cookie de sesión es Secure fuera de Development.
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = true,
        });

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password = PasswordDemo });
        response.EnsureSuccessStatusCode();
        return client;
    }

    public async Task InitializeAsync()
    {
        var builder = new NpgsqlConnectionStringBuilder(_connectionString);
        var database = builder.Database!;
        builder.Database = "postgres";

        await using var connection = new NpgsqlConnection(builder.ConnectionString);
        await connection.OpenAsync();

        await using (var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{database}\" WITH (FORCE)", connection))
        {
            await drop.ExecuteNonQueryAsync();
        }

        await using (var create = new NpgsqlCommand($"CREATE DATABASE \"{database}\"", connection))
        {
            await create.ExecuteNonQueryAsync();
        }
    }

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();
}
