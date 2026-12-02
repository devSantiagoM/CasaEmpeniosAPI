using CasaEmpenos.Modules.Clientes.Domain;

namespace CasaEmpenos.Modules.Clientes.Features;

public sealed record ClienteDto(
    Guid Id,
    string Cedula,
    DateOnly CedulaFechaExpedicion,
    string Nombres,
    string Apellidos,
    string NombreCompleto,
    string Domicilio,
    string? Telefono,
    string? Email,
    DateTimeOffset RegistradoEn)
{
    internal static ClienteDto Desde(Cliente c) => new(
        c.Id, c.Cedula, c.CedulaFechaExpedicion, c.Nombres, c.Apellidos, c.NombreCompleto,
        c.Domicilio, c.Telefono, c.Email, c.RegistradoEn);
}
