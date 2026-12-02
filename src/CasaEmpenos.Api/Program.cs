using System.Globalization;
using System.Text.Json.Serialization;
using CasaEmpenos.Api.Auth;
using CasaEmpenos.Api.Infrastructure;
using CasaEmpenos.Modules.Caja;
using CasaEmpenos.Modules.Clientes;
using CasaEmpenos.Modules.Contratos;
using CasaEmpenos.Modules.Ventas;
using CasaEmpenos.Shared;
using FluentValidation;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.OpenApi;

var builder = WebApplication.CreateBuilder(args);

ValidatorOptions.Global.LanguageManager.Culture = new CultureInfo("es");

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi(options =>
{
    // Los requests de cada slice son tipos anidados ("RegistrarCliente.Request"):
    // se antepone el nombre del slice para que el esquema OpenAPI y los tipos TypeScript generados sean legibles.
    options.CreateSchemaReferenceId = typeInfo =>
    {
        var id = OpenApiOptions.CreateDefaultSchemaReferenceId(typeInfo);
        var type = typeInfo.Type;
        return id is not null && type.IsNested && type.DeclaringType is not null
            ? type.DeclaringType.Name + id
            : id;
    };
});

// Detrás del proxy de la plataforma (Railway, Render, Fly...) para conocer el esquema real (https).
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services
    .AddSharedKernel(builder.Configuration)
    .AddAuth(builder.Environment)
    .AddClientesModule()
    .AddContratosModule(builder.Configuration)
    .AddCajaModule()
    .AddVentasModule();

var app = builder.Build();

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// El documento OpenAPI describe toda la API: solo se publica en Development
// (lo usa `npm run gen:api` en el front para generar los tipos).
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

// Para el health check de la plataforma; no expone datos.
app.MapGet("/health", () => TypedResults.Ok(new { status = "ok" })).AllowAnonymous().ExcludeFromDescription();

app.MapAuthEndpoints();
app.MapClientesEndpoints();
app.MapContratosEndpoints();
app.MapCajaEndpoints();
app.MapVentasEndpoints();

await app.PrepareDatabaseAsync();
await app.RunAsync();

/// <summary>Visible para WebApplicationFactory en los tests de integración.</summary>
public partial class Program;
