using CasaEmpenos.Shared.Domain;
using CasaEmpenos.Shared.Events;

namespace CasaEmpenos.Modules.Contratos.Contracts;

/// <summary>Se abrió un contrato: la casa desembolsa el capital.</summary>
public sealed record ContratoCreado(
    Guid ContratoId,
    long NumeroComprobante,
    Guid ClienteId,
    Moneda Moneda,
    decimal Capital,
    string Usuario) : IntegrationEvent;

/// <summary>El cliente pagó intereses y cargos; el contrato sigue vigente con un nuevo vencimiento.</summary>
public sealed record ContratoRenovado(
    Guid ContratoId,
    long NumeroComprobante,
    Moneda Moneda,
    decimal MontoCobrado,
    DateOnly NuevoVencimiento,
    string Usuario) : IntegrationEvent;

/// <summary>El cliente pagó todo y retiró su prenda.</summary>
public sealed record ContratoRescatado(
    Guid ContratoId,
    long NumeroComprobante,
    Moneda Moneda,
    decimal Capital,
    decimal InteresesYCargos,
    string Usuario) : IntegrationEvent
{
    public decimal Total => Capital + InteresesYCargos;
}
