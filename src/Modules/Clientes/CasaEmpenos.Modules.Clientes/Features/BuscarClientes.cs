using CasaEmpenos.Modules.Clientes.Domain;
using CasaEmpenos.Modules.Clientes.Infrastructure;
using CasaEmpenos.Shared.Results;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace CasaEmpenos.Modules.Clientes.Features;

internal static class BuscarClientes
{
    public sealed record Query(string? Q, int Pagina = 1, int Tamanio = 20);

    public static void Map(IEndpointRouteBuilder group) =>
        group.MapGet("/", Handle)
            .WithName(nameof(BuscarClientes))
            .WithSummary("Busca clientes por nombre o cédula")
            .Produces<Pagina<ClienteDto>>();

    private static async Task<IResult> Handle([AsParameters] Query query, ClientesDbContext db, CancellationToken ct)
    {
        var pagina = Math.Max(1, query.Pagina);
        var tamanio = Math.Clamp(query.Tamanio, 1, 100);

        var clientes = db.Clientes.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var texto = query.Q.Trim();
            var cedula = Cliente.NormalizarCedula(texto);
            clientes = clientes.Where(c =>
                c.Cedula.StartsWith(cedula) ||
                EF.Functions.ILike(c.Nombres + " " + c.Apellidos, $"%{texto}%"));
        }

        var total = await clientes.CountAsync(ct);
        var items = await clientes
            .OrderBy(c => c.Apellidos).ThenBy(c => c.Nombres)
            .Skip((pagina - 1) * tamanio)
            .Take(tamanio)
            .ToListAsync(ct);

        return TypedResults.Ok(new Pagina<ClienteDto>(items.Select(ClienteDto.Desde).ToList(), total, pagina, tamanio));
    }
}
