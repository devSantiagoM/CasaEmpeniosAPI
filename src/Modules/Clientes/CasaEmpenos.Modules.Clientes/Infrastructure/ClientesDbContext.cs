using CasaEmpenos.Modules.Clientes.Domain;
using CasaEmpenos.Shared.Outbox;
using CasaEmpenos.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CasaEmpenos.Modules.Clientes.Infrastructure;

internal sealed class ClientesDbContext(DbContextOptions<ClientesDbContext> options) : DbContext(options)
{
    public DbSet<Cliente> Clientes => Set<Cliente>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(ClientesModule.Schema);

        modelBuilder.Entity<Cliente>(builder =>
        {
            builder.ToTable("clientes");
            builder.HasKey(c => c.Id);
            builder.HasIndex(c => c.Cedula).IsUnique();
            builder.Property(c => c.Cedula).HasMaxLength(20);
            builder.Property(c => c.Nombres).HasMaxLength(100);
            builder.Property(c => c.Apellidos).HasMaxLength(100);
            builder.Property(c => c.Domicilio).HasMaxLength(250);
            builder.Property(c => c.Telefono).HasMaxLength(30);
            builder.Property(c => c.Email).HasMaxLength(150);
            builder.Property(c => c.RegistradoPor).HasMaxLength(150);
        });

        modelBuilder.AddOutboxAndInbox();
        modelBuilder.ApplySnakeCaseNames();
    }
}
