namespace CasaEmpenos.Modules.Contratos.Domain;

public sealed class Prenda
{
    private Prenda()
    {
    }

    public Guid Id { get; private set; }

    /// <summary>Descripción detallada (Ley 2283/03, art. 5 inc. a).</summary>
    public string Descripcion { get; private set; } = default!;

    public CategoriaPrenda Categoria { get; private set; }
    public decimal ValorTasacion { get; private set; }

    /// <summary>Datos propios de cada categoría (quilates y peso, marca/modelo/serie, IMEI...). Se guarda como jsonb.</summary>
    public Dictionary<string, string> Atributos { get; private set; } = new();

    internal static Prenda Crear(NuevaPrenda datos) => new()
    {
        Id = Guid.CreateVersion7(),
        Descripcion = datos.Descripcion.Trim(),
        Categoria = datos.Categoria,
        ValorTasacion = datos.ValorTasacion,
        Atributos = datos.Atributos is null
            ? new Dictionary<string, string>()
            : new Dictionary<string, string>(datos.Atributos),
    };
}
