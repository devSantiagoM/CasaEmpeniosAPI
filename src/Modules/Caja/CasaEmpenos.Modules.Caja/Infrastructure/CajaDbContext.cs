using CasaEmpenos.Modules.Caja.Domain;
using CasaEmpenos.Shared.Outbox;
using CasaEmpenos.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CasaEmpenos.Modules.Caja.Infrastructure;

internal sealed class CajaDbContext(DbContextOptions<CajaDbContext> options) : DbContext(options)
{
    public DbSet<MovimientoCaja> Movimientos => Set<MovimientoCaja>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(CajaModule.Schema);

        modelBuilder.Entity<MovimientoCaja>(builder =>
        {
            builder.ToTable("movimientos");
            builder.HasKey(m => m.Id);
            builder.HasIndex(m => m.RegistradoEn);
            builder.HasIndex(m => m.ContratoId);
            builder.Property(m => m.Tipo).HasConversion<string>().HasMaxLength(10);
            builder.Property(m => m.Moneda).HasConversion<string>().HasMaxLength(3);
            builder.Property(m => m.Monto).HasPrecision(18, 2);
            builder.Property(m => m.Concepto).HasMaxLength(250);
            builder.Property(m => m.Usuario).HasMaxLength(150);
        });

        // Caja no publica eventos, pero sí los consume: usa processed_messages (inbox).
        modelBuilder.AddOutboxAndInbox();
        modelBuilder.ApplySnakeCaseNames();
    }
}
