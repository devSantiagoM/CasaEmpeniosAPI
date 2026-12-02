using CasaEmpenos.Modules.Clientes.Contracts;
using Microsoft.EntityFrameworkCore;

namespace CasaEmpenos.Modules.Clientes.Infrastructure;

internal sealed class ClientesApi(ClientesDbContext db) : IClientesApi
{
    public Task<ClienteResumen?> ObtenerAsync(Guid clienteId, CancellationToken ct) =>
        db.Clientes
            .AsNoTracking()
            .Where(c => c.Id == clienteId)
            .Select(c => new ClienteResumen(
                c.Id,
                c.Nombres + " " + c.Apellidos,
                c.Cedula,
                c.CedulaFechaExpedicion,
                c.Domicilio))
            .SingleOrDefaultAsync(ct);
}
