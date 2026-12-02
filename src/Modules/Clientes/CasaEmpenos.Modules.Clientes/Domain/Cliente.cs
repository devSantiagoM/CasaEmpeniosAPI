using CasaEmpenos.Shared.Domain;
using CasaEmpenos.Shared.Results;

namespace CasaEmpenos.Modules.Clientes.Domain;

public sealed class Cliente : AggregateRoot
{
    private Cliente()
    {
    }

    public Guid Id { get; private set; }

    /// <summary>Número de cédula normalizado (sin puntos ni espacios).</summary>
    public string Cedula { get; private set; } = default!;

    /// <summary>La Ley 2283/03 (art. 5 inc. e) exige registrar la fecha de expedición.</summary>
    public DateOnly CedulaFechaExpedicion { get; private set; }

    public string Nombres { get; private set; } = default!;
    public string Apellidos { get; private set; } = default!;
    public string Domicilio { get; private set; } = default!;
    public string? Telefono { get; private set; }
    public string? Email { get; private set; }

    /// <summary>
    /// Momento en que el cliente aceptó la política de privacidad.
    /// Buena práctica alineada con la Ley 7593/2025 de datos personales; la base legal exacta debe validarse.
    /// </summary>
    public DateTimeOffset PoliticaPrivacidadAceptadaEn { get; private set; }

    public DateTimeOffset RegistradoEn { get; private set; }
    public string RegistradoPor { get; private set; } = default!;

    public string NombreCompleto => $"{Nombres} {Apellidos}";

    public static Result<Cliente> Registrar(
        string cedula,
        DateOnly cedulaFechaExpedicion,
        string nombres,
        string apellidos,
        string domicilio,
        string? telefono,
        string? email,
        bool aceptaPoliticaPrivacidad,
        DateOnly hoy,
        DateTimeOffset ahora,
        string usuario)
    {
        if (!aceptaPoliticaPrivacidad)
        {
            return ClienteErrores.SinAceptacionPrivacidad;
        }

        if (cedulaFechaExpedicion > hoy)
        {
            return ClienteErrores.FechaExpedicionFutura;
        }

        return new Cliente
        {
            Id = Guid.CreateVersion7(),
            Cedula = NormalizarCedula(cedula),
            CedulaFechaExpedicion = cedulaFechaExpedicion,
            Nombres = nombres.Trim(),
            Apellidos = apellidos.Trim(),
            Domicilio = domicilio.Trim(),
            Telefono = string.IsNullOrWhiteSpace(telefono) ? null : telefono.Trim(),
            Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant(),
            PoliticaPrivacidadAceptadaEn = ahora,
            RegistradoEn = ahora,
            RegistradoPor = usuario,
        };
    }

    public static string NormalizarCedula(string cedula) =>
        new string(cedula.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
}

public static class ClienteErrores
{
    public static readonly Error SinAceptacionPrivacidad = Error.BusinessRule(
        "clientes.sin_aceptacion_privacidad",
        "El cliente debe aceptar la política de privacidad para registrar sus datos.");

    public static readonly Error FechaExpedicionFutura = Error.Validation(
        "clientes.fecha_expedicion_futura",
        "La fecha de expedición de la cédula no puede ser futura.");

    public static readonly Error CedulaDuplicada = Error.Conflict(
        "clientes.cedula_duplicada",
        "Ya existe un cliente registrado con esa cédula.");

    public static Error NoEncontrado(Guid id) => Error.NotFound(
        "clientes.no_encontrado",
        $"No existe el cliente {id}.");
}
