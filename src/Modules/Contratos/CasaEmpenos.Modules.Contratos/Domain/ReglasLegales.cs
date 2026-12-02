namespace CasaEmpenos.Modules.Contratos.Domain;

/// <summary>
/// Parámetros que vienen de la ley. Cada constante indica su fuente para poder auditarla.
/// Ver docs/reglas-legales.md.
/// </summary>
public static class ReglasLegales
{
    /// <summary>Ley 2283/03, art. 4: intereses y cargos por períodos no menores a 30 días.</summary>
    public const int DiasPorPeriodo = 30;

    /// <summary>Ley 2283/03, art. 9: la prenda no redimida solo puede rematarse pasados 60 días del vencimiento.</summary>
    public const int DiasAntesDeRemate = 60;

    /// <summary>Ley 2283/03, art. 4: las expensas de conservación no pueden superar el 50% de la tasa de interés.</summary>
    public const decimal ConservacionMaximaSobreInteres = 0.5m;

    /// <summary>Ley 2339/03: el interés punitorio no puede superar el 30% del moratorio.</summary>
    public const decimal PunitorioMaximoSobreMoratorio = 0.3m;

    /// <summary>
    /// Convierte una tasa mensual en tasa efectiva anual, para compararla con el tope que publica el BCP
    /// (Ley 2283/03 art. 4, que remite al art. 44 de la Ley 489/95).
    /// </summary>
    public static decimal TasaEfectivaAnual(decimal tasaMensual) =>
        Math.Round((decimal)(Math.Pow((double)(1 + tasaMensual), 12) - 1), 6);

    public static decimal TasaMensualEquivalente(decimal tasaEfectivaAnual) =>
        Math.Round((decimal)(Math.Pow((double)(1 + tasaEfectivaAnual), 1.0 / 12) - 1), 6);
}
