namespace CasaEmpenos.Modules.Clientes.Contracts;

/// <summary>
/// Consulta síncrona entre módulos. Contratos la usa para copiar los datos del cliente
/// en el comprobante de empeño (Ley 2283/03, art. 8 inc. a).
/// </summary>
public interface IClientesApi
{
    Task<ClienteResumen?> ObtenerAsync(Guid clienteId, CancellationToken ct);
}

public sealed record ClienteResumen(
    Guid Id,
    string NombreCompleto,
    string Cedula,
    DateOnly CedulaFechaExpedicion,
    string Domicilio);
