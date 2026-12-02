using CasaEmpenos.Modules.Contratos.Contracts;
using CasaEmpenos.Modules.Contratos.Domain;
using static CasaEmpenos.Modules.Contratos.Tests.ContratoFixture;

namespace CasaEmpenos.Modules.Contratos.Tests;

public class ContratoTests
{
    [Fact]
    public void Al_abrirse_vence_en_un_plazo_y_registra_ContratoCreado()
    {
        var contrato = NuevoContrato();

        Assert.Equal(EstadoContrato.Vigente, contrato.Estado);
        Assert.Equal(Hoy.AddDays(30), contrato.VencimientoActual);

        var evento = Assert.IsType<ContratoCreado>(Assert.Single(contrato.Eventos));
        Assert.Equal(1_000_000m, evento.Capital);
    }

    [Fact]
    public void Pagar_antes_del_vencimiento_cobra_el_periodo_completo()
    {
        var contrato = NuevoContrato();

        var liquidacion = contrato.Liquidar(Hoy.AddDays(5));

        Assert.Equal(20_000m, liquidacion.InteresCorriente);  // 2% de 1.000.000
        Assert.Equal(10_000m, liquidacion.Conservacion);      // 1% de 1.000.000
        Assert.Equal(50_000m, liquidacion.GastoTasacion);
        Assert.Equal(0m, liquidacion.InteresMoratorio);
        Assert.Equal(1_080_000m, liquidacion.TotalRescate);
    }

    [Fact]
    public void Con_atraso_suma_moratorio_punitorio_y_conservacion_del_periodo_extra()
    {
        var contrato = NuevoContrato();

        var liquidacion = contrato.Liquidar(contrato.VencimientoActual.AddDays(10));

        Assert.Equal(1, liquidacion.PeriodosMora);
        Assert.Equal(20_000m, liquidacion.InteresMoratorio);  // misma tasa pactada (Ley 2339/03)
        Assert.Equal(6_000m, liquidacion.InteresPunitorio);   // 30% del moratorio
        Assert.Equal(20_000m, liquidacion.Conservacion);      // 2 períodos guardada
        Assert.Equal(116_000m, liquidacion.InteresesYCargos);
    }

    [Fact]
    public void Renovar_en_termino_extiende_un_plazo_desde_el_vencimiento_anterior()
    {
        var contrato = NuevoContrato();
        var vencimientoAnterior = contrato.VencimientoActual;
        contrato.LimpiarEventos();

        var resultado = contrato.Renovar(Hoy.AddDays(10), "cajero");

        Assert.True(resultado.IsSuccess);
        Assert.Equal(80_000m, resultado.Value.InteresesYCargos);
        Assert.Equal(vencimientoAnterior.AddDays(30), contrato.VencimientoActual);
        Assert.Equal(EstadoContrato.Vigente, contrato.Estado);

        var evento = Assert.IsType<ContratoRenovado>(Assert.Single(contrato.Eventos));
        Assert.Equal(80_000m, evento.MontoCobrado);

        // La tasación se cobra una sola vez.
        Assert.Equal(0m, contrato.Liquidar(contrato.VencimientoActual).GastoTasacion);
    }

    [Fact]
    public void Renovar_con_atraso_arranca_el_nuevo_periodo_despues_de_los_periodos_de_mora()
    {
        var contrato = NuevoContrato();
        var vencimientoAnterior = contrato.VencimientoActual;

        var resultado = contrato.Renovar(vencimientoAnterior.AddDays(40), "cajero");

        Assert.Equal(2, resultado.Value.PeriodosMora);
        Assert.Equal(vencimientoAnterior.AddDays(60), contrato.InicioPeriodoActual);
        Assert.Equal(vencimientoAnterior.AddDays(90), contrato.VencimientoActual);
    }

    [Fact]
    public void Rescatar_cierra_el_contrato_y_registra_ContratoRescatado()
    {
        var contrato = NuevoContrato();
        contrato.LimpiarEventos();

        var resultado = contrato.Rescatar(Hoy.AddDays(5), "cajero");

        Assert.True(resultado.IsSuccess);
        Assert.Equal(EstadoContrato.Rescatado, contrato.Estado);
        Assert.Equal(Hoy.AddDays(5), contrato.FechaCierre);

        var evento = Assert.IsType<ContratoRescatado>(Assert.Single(contrato.Eventos));
        Assert.Equal(1_080_000m, evento.Total);
    }

    [Fact]
    public void Un_contrato_rescatado_no_se_puede_volver_a_rescatar()
    {
        var contrato = NuevoContrato();
        contrato.Rescatar(Hoy, "cajero");

        var segundo = contrato.Rescatar(Hoy, "cajero");

        Assert.Equal("contratos.no_operable", segundo.Error!.Code);
    }

    [Theory]
    [InlineData(0, EstadoContrato.Vigente)]
    [InlineData(1, EstadoContrato.Vencido)]
    [InlineData(60, EstadoContrato.Vencido)]
    [InlineData(61, EstadoContrato.HabilitadoParaRemate)]
    public void El_estado_depende_de_los_dias_desde_el_vencimiento(int diasDespues, EstadoContrato esperado)
    {
        var contrato = NuevoContrato();

        Assert.Equal(esperado, contrato.EstadoAl(contrato.VencimientoActual.AddDays(diasDespues)));
    }

    [Fact]
    public void No_se_puede_publicar_el_aviso_de_remate_antes_de_los_60_dias()
    {
        var contrato = NuevoContrato();
        var dia = contrato.VencimientoActual.AddDays(30);

        var resultado = contrato.RegistrarAvisoRemate(dia, dia);

        Assert.Equal("contratos.no_habilitado_para_remate", resultado.Error!.Code);
    }

    [Fact]
    public void Despues_del_aviso_de_remate_el_cliente_ya_no_puede_rescatar()
    {
        var contrato = NuevoContrato();
        var dia = contrato.VencimientoActual.AddDays(62);

        Assert.True(contrato.RegistrarAvisoRemate(dia, dia).IsSuccess);
        var rescate = contrato.Rescatar(dia.AddDays(1), "cajero");

        Assert.Equal(EstadoContrato.AvisoRematePublicado, contrato.Estado);
        Assert.Equal("contratos.no_operable", rescate.Error!.Code);
    }

    [Fact]
    public void En_dolares_redondea_a_centavos()
    {
        var solicitud = SolicitudContrato.Validar(
            Cliente(), Shared.Domain.Moneda.USD, 1_000m,
            Condiciones(tasa: 0.0085m, conservacion: 0.004m, gastoTasacion: 7m),
            [Anillo(1_500m)], topeTasaEfectivaAnual: 0.11m);
        var contrato = Contrato.Abrir(2, solicitud.Value, Hoy, DateTimeOffset.UtcNow, "tester");

        var liquidacion = contrato.Liquidar(Hoy);

        Assert.Equal(8.50m, liquidacion.InteresCorriente);
        Assert.Equal(4.00m, liquidacion.Conservacion);
        Assert.Equal(1_019.50m, liquidacion.TotalRescate);
    }
}
