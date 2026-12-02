using CasaEmpenos.Shared.Domain;

namespace CasaEmpenos.Modules.Ventas.Domain;

/// <summary>
/// Artículo disponible para la venta en el mostrador. Por ahora se publica a mano;
/// el siguiente paso es crearlo a partir de un evento "ContratoAdjudicado" del módulo Contratos.
/// </summary>
public sealed class ArticuloEnVenta
{
    private ArticuloEnVenta()
    {
    }

    public Guid Id { get; private set; }
    public string Titulo { get; private set; } = default!;
    public string Descripcion { get; private set; } = default!;
    public string Categoria { get; private set; } = default!;
    public decimal Precio { get; private set; }
    public Moneda Moneda { get; private set; }
    public DateTimeOffset PublicadoEn { get; private set; }
    public bool Vendido { get; private set; }

    public static ArticuloEnVenta Publicar(
        string titulo, string descripcion, string categoria, decimal precio, Moneda moneda, DateTimeOffset ahora) => new()
    {
        Id = Guid.CreateVersion7(),
        Titulo = titulo.Trim(),
        Descripcion = descripcion.Trim(),
        Categoria = categoria.Trim(),
        Precio = moneda.Redondear(precio),
        Moneda = moneda,
        PublicadoEn = ahora,
    };
}
