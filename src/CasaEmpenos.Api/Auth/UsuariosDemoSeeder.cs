using CasaEmpenos.Shared.Auth;
using CasaEmpenos.Shared.Persistence;
using Microsoft.AspNetCore.Identity;

namespace CasaEmpenos.Api.Auth;

/// <summary>
/// Crea roles y un usuario por rol para la demo. La contraseña sale de configuración (Seed:PasswordDemo),
/// nunca del código.
/// </summary>
internal sealed class UsuariosDemoSeeder(
    RoleManager<IdentityRole> roleManager,
    UserManager<Usuario> userManager,
    IConfiguration configuration,
    ILogger<UsuariosDemoSeeder> logger) : IModuleSeeder
{
    private static readonly (string Email, string Nombre, string Rol)[] Usuarios =
    [
        ("admin@demo.py", "Administración", Roles.Admin),
        ("cajero@demo.py", "Cajero de turno", Roles.Cajero),
        ("tasador@demo.py", "Tasador", Roles.Tasador),
    ];

    public async Task SeedAsync(CancellationToken ct)
    {
        foreach (var rol in Roles.Todos)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
            }
        }

        var password = configuration["Seed:PasswordDemo"];
        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Seed:PasswordDemo no está configurado; no se crean usuarios de demo");
            return;
        }

        foreach (var (email, nombre, rol) in Usuarios)
        {
            if (await userManager.FindByEmailAsync(email) is not null)
            {
                continue;
            }

            var usuario = new Usuario { UserName = email, Email = email, EmailConfirmed = true, NombreCompleto = nombre };
            var resultado = await userManager.CreateAsync(usuario, password);

            if (!resultado.Succeeded)
            {
                throw new InvalidOperationException(
                    $"No se pudo crear {email}: {string.Join("; ", resultado.Errors.Select(e => e.Description))}");
            }

            await userManager.AddToRoleAsync(usuario, rol);
        }
    }
}
