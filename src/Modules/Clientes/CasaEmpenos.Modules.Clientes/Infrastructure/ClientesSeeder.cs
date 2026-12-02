using CasaEmpenos.Modules.Clientes.Domain;
using CasaEmpenos.Shared.Persistence;
using CasaEmpenos.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CasaEmpenos.Modules.Clientes.Infrastructure;

/// <summary>Clientes ficticios para la demo.</summary>
internal sealed class ClientesSeeder(ClientesDbContext db, ICalendario calendario) : IModuleSeeder
{
    public async Task SeedAsync(CancellationToken ct)
    {
        if (await db.Clientes.AnyAsync(ct))
        {
            return;
        }

        var hoy = calendario.Hoy();
        var ahora = calendario.Ahora();

        var demo = new[]
        {
            Cliente.Registrar("1.234.567", new DateOnly(2019, 3, 14), "María Fernanda", "Benítez Ortiz",
                "Avda. Mcal. López 1234, Asunción", "0981 123456", "maria.benitez@example.com", true, hoy, ahora, "seed"),
            Cliente.Registrar("3.456.789", new DateOnly(2021, 8, 2), "Carlos Andrés", "Giménez Rojas",
                "Calle Palma 456, Luque", "0972 654321", null, true, hoy, ahora, "seed"),
        };

        db.Clientes.AddRange(demo.Where(r => r.IsSuccess).Select(r => r.Value));
        await db.SaveChangesAsync(ct);
    }
}
