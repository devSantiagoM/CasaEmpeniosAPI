using CasaEmpenos.Shared.Domain;

namespace CasaEmpenos.Modules.Contratos.Domain;

public enum EstadoContrato
{
    Vigente,
    Vencido,

    /// <summary>Pasaron más de 60 días del vencimiento (Ley 2283/03, art. 9).</summary>
    HabilitadoParaRemate,

    /// <summary>Se publicó el aviso de remate: el cliente ya no puede rescatar.</summary>
    AvisoRematePublicado,

    Rescatado,
}

/// <summary>
/// Solo bienes muebles no registrables (Ley 2945/06, que modifica el art. 2 inc. c de la Ley 2283/03).
/// Por eso no existen categorías como vehículos.
/// </summary>
public enum CategoriaPrenda
{
    Joyeria,
    Electronica,
    Electrodomestico,
    Herramienta,
    InstrumentoMusical,
    Otro,
}

public sealed record CondicionesFinancieras(
    decimal TasaInteresMensual,
    decimal TasaConservacionMensual,
    decimal GastoTasacion,
    decimal FactorPunitorio,
    int PlazoDias);

/// <summary>Copia de los datos del cliente al momento del empeño, tal como deben figurar en el comprobante.</summary>
public sealed record DatosCliente(
    Guid Id,
    string NombreCompleto,
    string Cedula,
    DateOnly CedulaFechaExpedicion,
    string Domicilio);

public sealed record NuevaPrenda(
    string Descripcion,
    CategoriaPrenda Categoria,
    decimal ValorTasacion,
    IReadOnlyDictionary<string, string>? Atributos);

/// <summary>Lo que el cliente debe pagar a una fecha dada.</summary>
public sealed record Liquidacion(
    DateOnly Fecha,
    Moneda Moneda,
    decimal Capital,
    decimal InteresCorriente,
    decimal Conservacion,
    decimal GastoTasacion,
    decimal InteresMoratorio,
    decimal InteresPunitorio,
    int PeriodosCorrientes,
    int PeriodosMora,
    int DiasAtraso)
{
    public decimal InteresesYCargos => InteresCorriente + Conservacion + GastoTasacion + InteresMoratorio + InteresPunitorio;

    public decimal TotalRescate => Capital + InteresesYCargos;
}
