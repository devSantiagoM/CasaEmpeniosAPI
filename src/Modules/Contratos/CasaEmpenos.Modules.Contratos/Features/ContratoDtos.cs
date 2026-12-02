using CasaEmpenos.Modules.Contratos.Domain;
using CasaEmpenos.Shared.Domain;

namespace CasaEmpenos.Modules.Contratos.Features;

public sealed record PrendaDto(
    Guid Id,
    string Descripcion,
    CategoriaPrenda Categoria,
    decimal ValorTasacion,
    IReadOnlyDictionary<string, string> Atributos);

public sealed record ContratoDto(
    Guid Id,
    long NumeroComprobante,
    EstadoContrato Estado,
    Guid ClienteId,
    string ClienteNombre,
    string ClienteCedula,
    DateOnly ClienteCedulaFechaExpedicion,
    string ClienteDomicilio,
    Moneda Moneda,
    decimal Capital,
    decimal TasaInteresMensual,
    decimal TasaConservacionMensual,
    decimal GastoTasacion,
    decimal FactorPunitorio,
    int PlazoDias,
    DateOnly FechaInicio,
    DateOnly InicioPeriodoActual,
    DateOnly VencimientoActual,
    int Renovaciones,
    DateOnly? FechaAvisoRemate,
    DateOnly? FechaCierre,
    DateTimeOffset CreadoEn,
    string CreadoPor,
    IReadOnlyList<PrendaDto> Prendas,
    Liquidacion? LiquidacionAlDia)
{
    internal static ContratoDto Desde(Contrato c, DateOnly hoy) => new(
        c.Id, c.NumeroComprobante, c.EstadoAl(hoy),
        c.ClienteId, c.ClienteNombre, c.ClienteCedula, c.ClienteCedulaFechaExpedicion, c.ClienteDomicilio,
        c.Moneda, c.Capital, c.TasaInteresMensual, c.TasaConservacionMensual, c.GastoTasacion, c.FactorPunitorio,
        c.PlazoDias, c.FechaInicio, c.InicioPeriodoActual, c.VencimientoActual, c.Renovaciones,
        c.FechaAvisoRemate, c.FechaCierre, c.CreadoEn, c.CreadoPor,
        c.Prendas.Select(p => new PrendaDto(p.Id, p.Descripcion, p.Categoria, p.ValorTasacion, p.Atributos)).ToList(),
        c.EsOperableAl(hoy) ? c.Liquidar(hoy) : null);
}

public sealed record ContratoResumenDto(
    Guid Id,
    long NumeroComprobante,
    EstadoContrato Estado,
    string ClienteNombre,
    string ClienteCedula,
    Moneda Moneda,
    decimal Capital,
    DateOnly VencimientoActual,
    string Prendas)
{
    internal static ContratoResumenDto Desde(Contrato c, DateOnly hoy) => new(
        c.Id, c.NumeroComprobante, c.EstadoAl(hoy), c.ClienteNombre, c.ClienteCedula,
        c.Moneda, c.Capital, c.VencimientoActual,
        string.Join(", ", c.Prendas.Select(p => p.Descripcion)));
}

/// <summary>Resultado de una operación de caja sobre un contrato (renovación o rescate).</summary>
public sealed record OperacionContratoResponse(
    Guid ContratoId,
    long NumeroComprobante,
    EstadoContrato Estado,
    DateOnly VencimientoActual,
    Liquidacion LiquidacionCobrada,
    decimal MontoCobrado);
