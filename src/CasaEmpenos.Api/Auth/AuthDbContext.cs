using CasaEmpenos.Shared.Persistence;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CasaEmpenos.Api.Auth;

public sealed class Usuario : IdentityUser
{
    public string NombreCompleto { get; set; } = default!;
}

/// <summary>
/// Usuarios, roles y claves de Data Protection. Las claves se guardan en la base para que la cookie
/// de sesión siga siendo válida después de reiniciar o escalar el contenedor.
/// </summary>
internal sealed class AuthDbContext(DbContextOptions<AuthDbContext> options)
    : IdentityDbContext<Usuario>(options), IDataProtectionKeyContext
{
    public const string Schema = "identidad";

    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema(Schema);
        builder.Entity<Usuario>().Property(u => u.NombreCompleto).HasMaxLength(150);
        builder.Entity<DataProtectionKey>().ToTable("data_protection_keys");
        builder.ApplySnakeCaseNames();
    }
}
