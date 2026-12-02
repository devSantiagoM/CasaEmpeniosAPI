using CasaEmpenos.Modules.Contratos.Domain;
using CasaEmpenos.Shared.Domain;
using CasaEmpenos.Shared.Results;
using Microsoft.Extensions.Options;

namespace CasaEmpenos.Modules.Contratos.Infrastructure;

internal sealed class ContratosOptions
{
    /// <summary>Cada cuánto corre el job que marca contratos vencidos y habilitados para remate.</summary>
    public TimeSpan IntervaloVencimientos { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>
    /// Topes de tasa que publica el BCP cada mes (Ley 2339/03). Se aplica el último con "Desde" menor o igual a la fecha.
    /// Hay que cargar el valor nuevo todos los meses.
    /// </summary>
    public List<TopeTasaUsuraria> TopesTasaUsuraria { get; set; } = [];

    public CondicionesPorDefecto CondicionesPorDefecto { get; set; } = new();
}

internal sealed class TopeTasaUsuraria
{
    public DateOnly Desde { get; set; }
    public Moneda Moneda { get; set; }
    public decimal TasaEfectivaAnual { get; set; }
}

internal sealed class CondicionesPorDefecto
{
    public decimal TasaInteresMensual { get; set; } = 0.02m;
    public decimal TasaConservacionMensual { get; set; } = 0.01m;
    public decimal FactorPunitorio { get; set; } = 0.30m;
    public int PlazoDias { get; set; } = 30;
    public decimal GastoTasacionPyg { get; set; } = 50_000m;
    public decimal GastoTasacionUsd { get; set; } = 7m;
}

internal sealed class TopesTasa(IOptionsMonitor<ContratosOptions> options)
{
    public Result<decimal> Vigente(Moneda moneda, DateOnly fecha)
    {
        var tope = options.CurrentValue.TopesTasaUsuraria
            .Where(t => t.Moneda == moneda && t.Desde <= fecha)
            .OrderByDescending(t => t.Desde)
            .FirstOrDefault();

        if (tope is null)
        {
            return ContratoErrores.SinTopeConfigurado(moneda, fecha);
        }

        return tope.TasaEfectivaAnual;
    }
}
