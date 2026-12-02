using CasaEmpenos.Modules.Contratos.Domain;
using CasaEmpenos.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CasaEmpenos.Modules.Contratos.Infrastructure;

/// <summary>Marca contratos vencidos y habilitados para remate según la fecha de Paraguay.</summary>
internal sealed class VencimientosJob(
    IServiceScopeFactory scopeFactory,
    IOptions<ContratosOptions> options,
    ILogger<VencimientosJob> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.IntervaloVencimientos);

        do
        {
            try
            {
                await ProcesarAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Error actualizando vencimientos");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    internal async Task<int> ProcesarAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ContratosDbContext>();
        var hoy = scope.ServiceProvider.GetRequiredService<ICalendario>().Hoy();
        var limiteRemate = hoy.AddDays(-ReglasLegales.DiasAntesDeRemate);

        var candidatos = await db.Contratos
            .Where(c =>
                (c.Estado == EstadoContrato.Vigente && c.VencimientoActual < hoy) ||
                (c.Estado == EstadoContrato.Vencido && c.VencimientoActual < limiteRemate))
            .ToListAsync(ct);

        var cambios = candidatos.Count(c => c.ActualizarEstado(hoy));

        if (cambios > 0)
        {
            await db.SaveChangesAsync(ct);
            logger.LogInformation("{Cantidad} contratos cambiaron de estado al {Fecha}", cambios, hoy);
        }

        return cambios;
    }
}
