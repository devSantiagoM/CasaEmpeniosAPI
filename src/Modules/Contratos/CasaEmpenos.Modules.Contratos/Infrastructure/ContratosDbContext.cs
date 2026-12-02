using System.Text.Json;
using CasaEmpenos.Modules.Contratos.Domain;
using CasaEmpenos.Shared.Outbox;
using CasaEmpenos.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace CasaEmpenos.Modules.Contratos.Infrastructure;

internal sealed class ContratosDbContext(DbContextOptions<ContratosDbContext> options) : DbContext(options)
{
    public DbSet<Contrato> Contratos => Set<Contrato>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(ContratosModule.Schema);

        modelBuilder.Entity<Contrato>(builder =>
        {
            builder.ToTable("contratos");
            builder.HasKey(c => c.Id);
            builder.HasIndex(c => c.NumeroComprobante).IsUnique();
            builder.HasIndex(c => new { c.Estado, c.VencimientoActual });
            builder.HasIndex(c => c.ClienteId);
            builder.HasIndex(c => c.ClienteCedula);

            builder.Property(c => c.ClienteNombre).HasMaxLength(200);
            builder.Property(c => c.ClienteCedula).HasMaxLength(20);
            builder.Property(c => c.ClienteDomicilio).HasMaxLength(250);
            builder.Property(c => c.CreadoPor).HasMaxLength(150);
            builder.Property(c => c.Moneda).HasConversion<string>().HasMaxLength(3);
            builder.Property(c => c.Estado).HasConversion<string>().HasMaxLength(30);

            builder.Property(c => c.Capital).HasPrecision(18, 2);
            builder.Property(c => c.GastoTasacion).HasPrecision(18, 2);
            builder.Property(c => c.TasaInteresMensual).HasPrecision(9, 6);
            builder.Property(c => c.TasaConservacionMensual).HasPrecision(9, 6);
            builder.Property(c => c.FactorPunitorio).HasPrecision(9, 6);

            // Concurrencia optimista con la columna de sistema xmin (no se crea: PostgreSQL ya la tiene).
            // El nombre va explícito para que ApplySnakeCaseNames no la renombre a "version",
            // que la convertiría en una columna común que nadie completa.
            builder.Property(c => c.Version)
                .HasColumnName("xmin")
                .HasColumnType("xid")
                .IsRowVersion();

            builder.HasMany(c => c.Prendas)
                .WithOne()
                .HasForeignKey("ContratoId")
                .OnDelete(DeleteBehavior.Restrict);

            builder.Navigation(c => c.Prendas).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<Prenda>(builder =>
        {
            builder.ToTable("prendas");
            builder.HasKey(p => p.Id);
            builder.Property(p => p.Descripcion).HasMaxLength(500);
            builder.Property(p => p.Categoria).HasConversion<string>().HasMaxLength(30);
            builder.Property(p => p.ValorTasacion).HasPrecision(18, 2);
            builder.Property(p => p.Atributos)
                .HasColumnType("jsonb")
                .HasConversion(
                    v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                    v => JsonSerializer.Deserialize<Dictionary<string, string>>(v, (JsonSerializerOptions?)null)
                         ?? new Dictionary<string, string>(),
                    new ValueComparer<Dictionary<string, string>>(
                        (a, b) => JsonSerializer.Serialize(a, (JsonSerializerOptions?)null) ==
                                  JsonSerializer.Serialize(b, (JsonSerializerOptions?)null),
                        d => JsonSerializer.Serialize(d, (JsonSerializerOptions?)null).GetHashCode(),
                        d => new Dictionary<string, string>(d)));
        });

        // Numeración correlativa sin saltos: una fila contador que se actualiza dentro de la misma transacción
        // que el contrato. Una secuencia de PostgreSQL no sirve: no se revierte si la transacción falla.
        modelBuilder.Entity<Numerador>(builder =>
        {
            builder.ToTable("numeradores");
            builder.HasKey(n => n.Nombre);
            builder.Property(n => n.Nombre).HasMaxLength(50);
            builder.HasData(new Numerador { Nombre = Numerador.ComprobanteEmpeno, Ultimo = 0 });
        });

        modelBuilder.AddOutboxAndInbox();
        modelBuilder.ApplySnakeCaseNames();
    }

    /// <summary>Debe llamarse dentro de una transacción explícita: bloquea la fila hasta el commit.</summary>
    public async Task<long> SiguienteNumeroComprobanteAsync(CancellationToken ct)
    {
        var numeros = await Database
            .SqlQueryRaw<long>(
                "UPDATE contratos.numeradores SET ultimo = ultimo + 1 WHERE nombre = {0} RETURNING ultimo AS \"Value\"",
                Numerador.ComprobanteEmpeno)
            .ToListAsync(ct);

        return numeros.Single();
    }
}

internal sealed class Numerador
{
    public const string ComprobanteEmpeno = "comprobante_empeno";

    public string Nombre { get; set; } = default!;
    public long Ultimo { get; set; }
}
