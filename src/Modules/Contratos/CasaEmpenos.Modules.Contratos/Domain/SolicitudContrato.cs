using CasaEmpenos.Shared.Domain;
using CasaEmpenos.Shared.Results;

namespace CasaEmpenos.Modules.Contratos.Domain;

/// <summary>
/// Datos de un contrato nuevo, ya validados contra las reglas legales.
/// Se valida antes de pedir el número de comprobante, así una solicitud rechazada no consume número.
/// </summary>
public sealed class SolicitudContrato
{
    private SolicitudContrato(
        DatosCliente cliente,
        Moneda moneda,
        decimal capital,
        CondicionesFinancieras condiciones,
        IReadOnlyList<NuevaPrenda> prendas)
    {
        Cliente = cliente;
        Moneda = moneda;
        Capital = capital;
        Condiciones = condiciones;
        Prendas = prendas;
    }

    public DatosCliente Cliente { get; }
    public Moneda Moneda { get; }
    public decimal Capital { get; }
    public CondicionesFinancieras Condiciones { get; }
    public IReadOnlyList<NuevaPrenda> Prendas { get; }

    public static Result<SolicitudContrato> Validar(
        DatosCliente cliente,
        Moneda moneda,
        decimal capital,
        CondicionesFinancieras condiciones,
        IReadOnlyList<NuevaPrenda> prendas,
        decimal topeTasaEfectivaAnual)
    {
        if (prendas.Count == 0)
        {
            return ContratoErrores.SinPrendas;
        }

        if (prendas.Any(p => p.ValorTasacion <= 0))
        {
            return ContratoErrores.ValorTasacionInvalido;
        }

        if (capital <= 0)
        {
            return ContratoErrores.CapitalInvalido;
        }

        if (capital > prendas.Sum(p => p.ValorTasacion))
        {
            return ContratoErrores.CapitalSuperaTasacion;
        }

        if (condiciones.PlazoDias < ReglasLegales.DiasPorPeriodo ||
            condiciones.PlazoDias % ReglasLegales.DiasPorPeriodo != 0)
        {
            return ContratoErrores.PlazoInvalido;
        }

        if (condiciones.TasaInteresMensual <= 0)
        {
            return ContratoErrores.TasaInvalida;
        }

        if (condiciones.TasaConservacionMensual < 0 ||
            condiciones.TasaConservacionMensual > condiciones.TasaInteresMensual * ReglasLegales.ConservacionMaximaSobreInteres)
        {
            return ContratoErrores.ConservacionExcedeLimite;
        }

        if (condiciones.FactorPunitorio < 0 ||
            condiciones.FactorPunitorio > ReglasLegales.PunitorioMaximoSobreMoratorio)
        {
            return ContratoErrores.PunitorioExcedeLimite;
        }

        if (condiciones.GastoTasacion < 0)
        {
            return ContratoErrores.GastoTasacionInvalido;
        }

        var tasaEfectivaAnual = ReglasLegales.TasaEfectivaAnual(condiciones.TasaInteresMensual);
        if (tasaEfectivaAnual > topeTasaEfectivaAnual)
        {
            return ContratoErrores.TasaUsuraria(tasaEfectivaAnual, topeTasaEfectivaAnual);
        }

        return new SolicitudContrato(
            cliente,
            moneda,
            moneda.Redondear(capital),
            condiciones with { GastoTasacion = moneda.Redondear(condiciones.GastoTasacion) },
            prendas);
    }
}
