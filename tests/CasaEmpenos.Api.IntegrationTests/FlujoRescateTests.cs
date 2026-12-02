using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CasaEmpenos.Modules.Contratos.Contracts;
using CasaEmpenos.Shared.Domain;
using CasaEmpenos.Shared.Events;
using Microsoft.Extensions.DependencyInjection;

namespace CasaEmpenos.Api.IntegrationTests;

/// <summary>
/// Prueba el outbox de punta a punta: Contratos guarda el evento en su outbox,
/// el OutboxProcessor lo entrega y Caja registra el movimiento.
/// </summary>
public sealed class FlujoRescateTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private sealed record IdResponse(Guid Id);
    private sealed record ContratoCreadoResponse(Guid Id, long NumeroComprobante);
    private sealed record MovimientoResponse(Guid Id, string Tipo, string Concepto, string Moneda, decimal Monto, Guid? ContratoId);

    [Fact]
    public async Task Rescatar_un_contrato_registra_el_desembolso_y_el_ingreso_en_caja()
    {
        var tasador = await factory.LoginAsync("tasador@demo.py");
        var cajero = await factory.LoginAsync("cajero@demo.py");

        var contratoId = await AbrirContratoAsync(tasador, cedula: "4567890");

        var rescate = await cajero.PostAsync($"/api/v1/contratos/{contratoId}/rescate", null);
        Assert.Equal(HttpStatusCode.OK, rescate.StatusCode);

        var movimientos = await EsperarAsync(
            () => cajero.GetFromJsonAsync<List<MovimientoResponse>>($"/api/v1/caja/movimientos?contratoId={contratoId}", Json),
            lista => lista is { Count: 2 });

        Assert.Contains(movimientos, m => m.Tipo == "Egreso" && m.Monto == 1_000_000m);
        Assert.Contains(movimientos, m => m.Tipo == "Ingreso" && m.Monto == 1_080_000m);
    }

    [Fact]
    public async Task Un_evento_entregado_dos_veces_no_duplica_el_movimiento()
    {
        var cajero = await factory.LoginAsync("cajero@demo.py");
        var contratoId = Guid.NewGuid();
        var evento = new ContratoRescatado(contratoId, 999, Moneda.PYG, 500_000m, 40_000m, "test");

        // Simula lo que pasa si la app se cae después de procesar pero antes de marcar el mensaje.
        for (var i = 0; i < 2; i++)
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var handler = scope.ServiceProvider.GetRequiredService<IIntegrationEventHandler<ContratoRescatado>>();
            await handler.Handle(evento, CancellationToken.None);
        }

        var movimientos = await cajero.GetFromJsonAsync<List<MovimientoResponse>>(
            $"/api/v1/caja/movimientos?contratoId={contratoId}", Json);

        Assert.Single(movimientos!);
    }

    [Fact]
    public async Task Un_cajero_no_puede_abrir_contratos()
    {
        var cajero = await factory.LoginAsync("cajero@demo.py");

        var respuesta = await cajero.PostAsJsonAsync("/api/v1/contratos", new { }, Json);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Theory]
    [InlineData("/api/v1/clientes")]
    [InlineData("/api/v1/contratos")]
    [InlineData("/api/v1/caja/saldo")]
    [InlineData("/api/v1/ventas/articulos")]
    [InlineData("/api/auth/me")]
    public async Task Sin_sesion_la_API_responde_401(string ruta)
    {
        var anonimo = factory.CreateClient();

        var respuesta = await anonimo.GetAsync(ruta);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task El_documento_OpenAPI_no_se_publica_fuera_de_Development()
    {
        var anonimo = factory.CreateClient();

        var respuesta = await anonimo.GetAsync("/openapi/v1.json");

        // Con la política por defecto (denegar), una ruta inexistente responde 401 sin sesión.
        Assert.NotEqual(HttpStatusCode.OK, respuesta.StatusCode);
    }

    private static async Task<Guid> AbrirContratoAsync(HttpClient tasador, string cedula)
    {
        var cliente = await tasador.PostAsJsonAsync("/api/v1/clientes", new
        {
            cedula,
            cedulaFechaExpedicion = "2019-05-10",
            nombres = "Juan",
            apellidos = "Pérez",
            domicilio = "Luque",
            aceptaPoliticaPrivacidad = true,
        }, Json);
        cliente.EnsureSuccessStatusCode();
        var clienteId = (await cliente.Content.ReadFromJsonAsync<IdResponse>(Json))!.Id;

        var contrato = await tasador.PostAsJsonAsync("/api/v1/contratos", new
        {
            clienteId,
            moneda = "PYG",
            capital = 1_000_000,
            plazoDias = 30,
            tasaInteresMensual = 0.02,
            tasaConservacionMensual = 0.01,
            gastoTasacion = 50_000,
            factorPunitorio = 0.3,
            prendas = new[]
            {
                new { descripcion = "Cadena de oro 18k, 12 g", categoria = "Joyeria", valorTasacion = 2_000_000 },
            },
        }, Json);

        Assert.Equal(HttpStatusCode.Created, contrato.StatusCode);
        return (await contrato.Content.ReadFromJsonAsync<ContratoCreadoResponse>(Json))!.Id;
    }

    private static async Task<T> EsperarAsync<T>(Func<Task<T?>> consulta, Func<T?, bool> condicion)
    {
        var limite = DateTime.UtcNow.AddSeconds(15);

        while (true)
        {
            var valor = await consulta();
            if (condicion(valor))
            {
                return valor!;
            }

            if (DateTime.UtcNow > limite)
            {
                throw new TimeoutException("El outbox no entregó el evento a tiempo.");
            }

            await Task.Delay(200);
        }
    }
}
