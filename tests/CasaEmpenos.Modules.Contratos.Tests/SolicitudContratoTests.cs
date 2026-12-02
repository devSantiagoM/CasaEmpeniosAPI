using CasaEmpenos.Modules.Contratos.Domain;
using CasaEmpenos.Shared.Domain;
using static CasaEmpenos.Modules.Contratos.Tests.ContratoFixture;

namespace CasaEmpenos.Modules.Contratos.Tests;

/// <summary>Las reglas legales se prueban sin base de datos: viven en el dominio.</summary>
public class SolicitudContratoTests
{
    [Fact]
    public void Acepta_una_tasa_dentro_del_tope_del_BCP()
    {
        // 2% mensual equivale a 26,82% efectivo anual, por debajo del 27,07%.
        var resultado = SolicitudContrato.Validar(Cliente(), Moneda.PYG, 1_000_000m, Condiciones(tasa: 0.02m), [Anillo()], TopePyg);

        Assert.True(resultado.IsSuccess);
    }

    [Fact]
    public void Rechaza_una_tasa_usuraria()
    {
        // 3% mensual equivale a 42,58% efectivo anual.
        var resultado = SolicitudContrato.Validar(Cliente(), Moneda.PYG, 1_000_000m, Condiciones(tasa: 0.03m, conservacion: 0.01m), [Anillo()], TopePyg);

        Assert.True(resultado.IsFailure);
        Assert.Equal("contratos.tasa_usuraria", resultado.Error!.Code);
    }

    [Fact]
    public void Rechaza_conservacion_mayor_al_50_por_ciento_del_interes()
    {
        var resultado = SolicitudContrato.Validar(Cliente(), Moneda.PYG, 1_000_000m, Condiciones(tasa: 0.02m, conservacion: 0.011m), [Anillo()], TopePyg);

        Assert.Equal("contratos.conservacion_excede_limite", resultado.Error!.Code);
    }

    [Fact]
    public void Rechaza_punitorio_mayor_al_30_por_ciento_del_moratorio()
    {
        var resultado = SolicitudContrato.Validar(Cliente(), Moneda.PYG, 1_000_000m, Condiciones(punitorio: 0.31m), [Anillo()], TopePyg);

        Assert.Equal("contratos.punitorio_excede_limite", resultado.Error!.Code);
    }

    [Theory]
    [InlineData(15)]
    [InlineData(45)]
    public void Rechaza_plazos_que_no_son_multiplos_de_30_dias(int plazo)
    {
        var resultado = SolicitudContrato.Validar(Cliente(), Moneda.PYG, 1_000_000m, Condiciones(plazo: plazo), [Anillo()], TopePyg);

        Assert.Equal("contratos.plazo_invalido", resultado.Error!.Code);
    }

    [Fact]
    public void Rechaza_un_capital_mayor_al_valor_de_tasacion()
    {
        var resultado = SolicitudContrato.Validar(Cliente(), Moneda.PYG, 2_500_000m, Condiciones(), [Anillo(2_000_000m)], TopePyg);

        Assert.Equal("contratos.capital_supera_tasacion", resultado.Error!.Code);
    }

    [Fact]
    public void Rechaza_un_contrato_sin_prendas()
    {
        var resultado = SolicitudContrato.Validar(Cliente(), Moneda.PYG, 1_000_000m, Condiciones(), [], TopePyg);

        Assert.Equal("contratos.sin_prendas", resultado.Error!.Code);
    }
}
