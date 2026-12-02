using CasaEmpenos.Modules.Ventas.Domain;
using CasaEmpenos.Shared.Domain;
using CasaEmpenos.Shared.Outbox;
using CasaEmpenos.Shared.Persistence;
using CasaEmpenos.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CasaEmpenos.Modules.Ventas.Infrastructure;

internal sealed class VentasDbContext(DbContextOptions<VentasDbContext> options) : DbContext(options)
{
    public DbSet<ArticuloEnVenta> Articulos => Set<ArticuloEnVenta>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(VentasModule.Schema);

        modelBuilder.Entity<ArticuloEnVenta>(builder =>
        {
            builder.ToTable("articulos");
            builder.HasKey(a => a.Id);
            builder.Property(a => a.Titulo).HasMaxLength(150);
            builder.Property(a => a.Descripcion).HasMaxLength(1000);
            builder.Property(a => a.Categoria).HasMaxLength(50);
            builder.Property(a => a.Precio).HasPrecision(18, 2);
            builder.Property(a => a.Moneda).HasConversion<string>().HasMaxLength(3);
        });

        // Preparado para consumir eventos de Contratos (adjudicaciones) en el próximo paso.
        modelBuilder.AddOutboxAndInbox();
        modelBuilder.ApplySnakeCaseNames();
    }
}

/// <summary>Artículos ficticios para que la lista de ventas de la demo no esté vacía.</summary>
internal sealed class VentasSeeder(VentasDbContext db, ICalendario calendario) : IModuleSeeder
{
    public async Task SeedAsync(CancellationToken ct)
    {
        if (await db.Articulos.AnyAsync(ct))
        {
            return;
        }

        var ahora = calendario.Ahora();
        db.Articulos.AddRange(
            ArticuloEnVenta.Publicar("Anillo de oro 18k", "Anillo de oro 18 quilates, 4,2 g, talle 16. Tasado y verificado.",
                "Joyería", 1_850_000m, Moneda.PYG, ahora),
            ArticuloEnVenta.Publicar("Notebook 14\" 16 GB RAM", "Procesador de 8 núcleos, SSD de 512 GB, batería en buen estado.",
                "Electrónica", 3_900_000m, Moneda.PYG, ahora),
            ArticuloEnVenta.Publicar("Taladro percutor 800 W", "Incluye maletín y juego de mechas. Probado en el local.",
                "Herramientas", 420_000m, Moneda.PYG, ahora),
            ArticuloEnVenta.Publicar("Guitarra electroacústica", "Cuerdas nuevas, afinador incorporado, con funda.",
                "Instrumentos", 1_200_000m, Moneda.PYG, ahora));

        await db.SaveChangesAsync(ct);
    }
}
