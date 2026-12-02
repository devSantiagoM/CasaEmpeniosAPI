using CasaEmpenos.Modules.Contratos.Domain;
using CasaEmpenos.Shared.Domain;

namespace CasaEmpenos.Modules.Contratos.Tests;

internal static class ContratoFixture
{
    public static readonly DateOnly Hoy = new(2026, 12, 1);

    /// <summary>Tope del BCP para noviembre de 2026 en guaraníes.</summary>
    public const decimal TopePyg = 0.2707m;

    public static DatosCliente Cliente() =>
        new(Guid.NewGuid(), "María Benítez", "1234567", new DateOnly(2019, 3, 14), "Asunción");

    public static CondicionesFinancieras Condiciones(
        decimal tasa = 0.02m,
        decimal conservacion = 0.01m,
        decimal gastoTasacion = 50_000m,
        decimal punitorio = 0.30m,
        int plazo = 30) =>
        new(tasa, conservacion, gastoTasacion, punitorio, plazo);

    public static NuevaPrenda Anillo(decimal valor = 2_000_000m) =>
        new("Anillo de oro 18k, 4,2 g", CategoriaPrenda.Joyeria, valor, null);

    /// <summary>Capital 1.000.000 Gs, 2% mensual, 1% conservación, 50.000 Gs de tasación, 30 días.</summary>
    public static Contrato NuevoContrato(CondicionesFinancieras? condiciones = null, decimal capital = 1_000_000m)
    {
        var solicitud = SolicitudContrato.Validar(
            Cliente(), Moneda.PYG, capital, condiciones ?? Condiciones(), [Anillo()], TopePyg);

        Assert.True(solicitud.IsSuccess, solicitud.Error?.Message);
        return Contrato.Abrir(1, solicitud.Value, Hoy, DateTimeOffset.UtcNow, "tester");
    }
}
