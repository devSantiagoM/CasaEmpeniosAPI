using CasaEmpenos.Modules.Ventas.Domain;
using CasaEmpenos.Modules.Ventas.Infrastructure;
using CasaEmpenos.Shared.Auth;
using CasaEmpenos.Shared.Domain;
using CasaEmpenos.Shared.Http;
using CasaEmpenos.Shared.Time;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace CasaEmpenos.Modules.Ventas.Features;

public sealed record ArticuloEnVentaDto(
    Guid Id,
    string Titulo,
    string Descripcion,
    string Categoria,
    decimal Precio,
    Moneda Moneda,
    DateTimeOffset PublicadoEn)
{
    internal static ArticuloEnVentaDto Desde(ArticuloEnVenta a) =>
        new(a.Id, a.Titulo, a.Descripcion, a.Categoria, a.Precio, a.Moneda, a.PublicadoEn);
}

/// <summary>Artículos disponibles para vender en el mostrador. Uso interno: requiere sesión.</summary>
internal static class ListarArticulos
{
    public static void Map(IEndpointRouteBuilder group) =>
        group.MapGet("/articulos", Handle)
            .WithName(nameof(ListarArticulos))
            .WithSummary("Artículos disponibles para la venta")
            .Produces<List<ArticuloEnVentaDto>>();

    private static async Task<IResult> Handle(VentasDbContext db, CancellationToken ct)
    {
        var articulos = await db.Articulos
            .AsNoTracking()
            .Where(a => !a.Vendido)
            .OrderByDescending(a => a.PublicadoEn)
            .ToListAsync(ct);

        return TypedResults.Ok(articulos.Select(ArticuloEnVentaDto.Desde).ToList());
    }
}

internal static class PublicarArticulo
{
    public sealed record Request(string Titulo, string Descripcion, string Categoria, decimal Precio, Moneda Moneda);

    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(r => r.Titulo).NotEmpty().MaximumLength(150);
            RuleFor(r => r.Descripcion).NotEmpty().MaximumLength(1000);
            RuleFor(r => r.Categoria).NotEmpty().MaximumLength(50);
            RuleFor(r => r.Precio).GreaterThan(0);
            RuleFor(r => r.Moneda).IsInEnum();
        }
    }

    public static void Map(IEndpointRouteBuilder group) =>
        group.MapPost("/articulos", Handle)
            .WithValidation<Request>()
            .RequireAuthorization(Politicas.Administrar)
            .WithName(nameof(PublicarArticulo))
            .WithSummary("Publica un artículo para la venta")
            .Produces<ArticuloEnVentaDto>(StatusCodes.Status201Created);

    private static async Task<IResult> Handle(Request request, VentasDbContext db, ICalendario calendario, CancellationToken ct)
    {
        var articulo = ArticuloEnVenta.Publicar(
            request.Titulo, request.Descripcion, request.Categoria, request.Precio, request.Moneda, calendario.Ahora());

        db.Articulos.Add(articulo);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created($"/api/v1/ventas/articulos/{articulo.Id}", ArticuloEnVentaDto.Desde(articulo));
    }
}
