using Microsoft.Extensions.Options;

namespace CasaEmpenos.Shared.Time;

/// <summary>
/// Fecha "de negocio": los vencimientos se cuentan en días de Paraguay, no en UTC.
/// Un contrato que vence hoy no puede pasar a vencido a las 21:00 de Asunción porque en UTC ya es mañana.
/// </summary>
public interface ICalendario
{
    DateTimeOffset Ahora();
    DateOnly Hoy();
    DateTimeOffset InicioDelDia(DateOnly fecha);
}

public sealed class CalendarioOptions
{
    public string ZonaHoraria { get; set; } = "America/Asuncion";
}

internal sealed class Calendario(TimeProvider timeProvider, IOptions<CalendarioOptions> options) : ICalendario
{
    private readonly TimeZoneInfo _zona = TimeZoneInfo.FindSystemTimeZoneById(options.Value.ZonaHoraria);

    public DateTimeOffset Ahora() => timeProvider.GetUtcNow();

    public DateOnly Hoy() => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(Ahora(), _zona).DateTime);

    public DateTimeOffset InicioDelDia(DateOnly fecha)
    {
        var local = fecha.ToDateTime(TimeOnly.MinValue);
        return new DateTimeOffset(local, _zona.GetUtcOffset(local)).ToUniversalTime();
    }
}
