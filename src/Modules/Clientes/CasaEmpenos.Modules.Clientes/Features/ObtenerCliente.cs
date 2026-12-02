using CasaEmpenos.Modules.Clientes.Domain;
using CasaEmpenos.Modules.Clientes.Infrastructure;
using CasaEmpenos.Shared.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace CasaEmpenos.Modules.Clientes.Features;

internal static class ObtenerCliente
{
    public static void Map(IEndpointRouteBuilder group) =>
        group.MapGet("/{id:guid}", Handle)
            .WithName(nameof(ObtenerCliente))
            .WithSummary("Obtiene un cliente por id")
            .Produces<ClienteDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> Handle(Guid id, ClientesDbContext db, CancellationToken ct)
    {
        var cliente = await db.Clientes.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, ct);

        return cliente is null
            ? ClienteErrores.NoEncontrado(id).ToProblem()
            : TypedResults.Ok(ClienteDto.Desde(cliente));
    }
}
