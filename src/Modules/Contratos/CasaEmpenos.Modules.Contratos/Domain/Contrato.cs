using CasaEmpenos.Modules.Contratos.Contracts;
using CasaEmpenos.Shared.Domain;
using CasaEmpenos.Shared.Results;

namespace CasaEmpenos.Modules.Contratos.Domain;

/// <summary>
/// Contrato de empeño. Es el núcleo del dominio: aplica las reglas de la Ley 2283/03 y la Ley 2339/03
/// y registra los eventos que consumen otros módulos (Caja).
/// </summary>
public sealed class Contrato : AggregateRoot
{
    private static readonly EstadoContrato[] EstadosOperables =
        [EstadoContrato.Vigente, EstadoContrato.Vencido, EstadoContrato.HabilitadoParaRemate];

    private readonly List<Prenda> _prendas = [];

    private Contrato()
    {
    }

    public Guid Id { get; private set; }

    /// <summary>Número correlativo del "Comprobante de Empeño" (Ley 2283/03, art. 8 inc. a).</summary>
    public long NumeroComprobante { get; private set; }

    public Guid ClienteId { get; private set; }
    public string ClienteNombre { get; private set; } = default!;
    public string ClienteCedula { get; private set; } = default!;
    public DateOnly ClienteCedulaFechaExpedicion { get; private set; }
    public string ClienteDomicilio { get; private set; } = default!;

    public Moneda Moneda { get; private set; }
    public decimal Capital { get; private set; }
    public decimal TasaInteresMensual { get; private set; }
    public decimal TasaConservacionMensual { get; private set; }
    public decimal GastoTasacion { get; private set; }
    public decimal FactorPunitorio { get; private set; }
    public int PlazoDias { get; private set; }
    public bool TasacionCobrada { get; private set; }

    public DateOnly FechaInicio { get; private set; }
    public DateOnly InicioPeriodoActual { get; private set; }
    public DateOnly VencimientoActual { get; private set; }
    public int Renovaciones { get; private set; }

    public EstadoContrato Estado { get; private set; }
    public DateOnly? FechaAvisoRemate { get; private set; }
    public DateOnly? FechaCierre { get; private set; }

    public DateTimeOffset CreadoEn { get; private set; }
    public string CreadoPor { get; private set; } = default!;

    /// <summary>Concurrencia optimista (columna xmin de PostgreSQL): evita cobrar dos veces el mismo rescate.</summary>
    public uint Version { get; private set; }

    public IReadOnlyList<Prenda> Prendas => _prendas.AsReadOnly();

    public static Contrato Abrir(
        long numeroComprobante,
        SolicitudContrato solicitud,
        DateOnly hoy,
        DateTimeOffset ahora,
        string usuario)
    {
        var condiciones = solicitud.Condiciones;

        var contrato = new Contrato
        {
            Id = Guid.CreateVersion7(),
            NumeroComprobante = numeroComprobante,
            ClienteId = solicitud.Cliente.Id,
            ClienteNombre = solicitud.Cliente.NombreCompleto,
            ClienteCedula = solicitud.Cliente.Cedula,
            ClienteCedulaFechaExpedicion = solicitud.Cliente.CedulaFechaExpedicion,
            ClienteDomicilio = solicitud.Cliente.Domicilio,
            Moneda = solicitud.Moneda,
            Capital = solicitud.Capital,
            TasaInteresMensual = condiciones.TasaInteresMensual,
            TasaConservacionMensual = condiciones.TasaConservacionMensual,
            GastoTasacion = condiciones.GastoTasacion,
            FactorPunitorio = condiciones.FactorPunitorio,
            PlazoDias = condiciones.PlazoDias,
            FechaInicio = hoy,
            InicioPeriodoActual = hoy,
            VencimientoActual = hoy.AddDays(condiciones.PlazoDias),
            Estado = EstadoContrato.Vigente,
            CreadoEn = ahora,
            CreadoPor = usuario,
        };

        contrato._prendas.AddRange(solicitud.Prendas.Select(Prenda.Crear));

        contrato.Registrar(new ContratoCreado(
            contrato.Id, contrato.NumeroComprobante, contrato.ClienteId, contrato.Moneda, contrato.Capital, usuario));

        return contrato;
    }

    /// <summary>
    /// Calcula lo que el cliente debe a una fecha. Reglas:
    /// <list type="bullet">
    /// <item>El período en curso se cobra completo, aunque se pague antes (art. 8 inc. c: intereses hasta el vencimiento).</item>
    /// <item>Cada período de 30 días de atraso, o fracción, genera interés moratorio a la misma tasa pactada (Ley 2339/03).</item>
    /// <item>El punitorio es un porcentaje del moratorio, con tope del 30%.</item>
    /// <item>La conservación se cobra por cada período en que la prenda estuvo guardada.</item>
    /// <item>El gasto de tasación se cobra una sola vez.</item>
    /// <item>Interés simple: nunca se capitalizan intereses.</item>
    /// </list>
    /// </summary>
    public Liquidacion Liquidar(DateOnly fecha)
    {
        var periodosCorrientes = PlazoDias / ReglasLegales.DiasPorPeriodo;
        var diasAtraso = Math.Max(0, fecha.DayNumber - VencimientoActual.DayNumber);
        var periodosMora = (int)Math.Ceiling(diasAtraso / (double)ReglasLegales.DiasPorPeriodo);

        var interesCorriente = Redondear(Capital * TasaInteresMensual * periodosCorrientes);
        var conservacion = Redondear(Capital * TasaConservacionMensual * (periodosCorrientes + periodosMora));
        var moratorio = Redondear(Capital * TasaInteresMensual * periodosMora);
        var punitorio = Redondear(moratorio * FactorPunitorio);
        var tasacion = TasacionCobrada ? 0m : GastoTasacion;

        return new Liquidacion(
            fecha, Moneda, Capital,
            interesCorriente, conservacion, tasacion, moratorio, punitorio,
            periodosCorrientes, periodosMora, diasAtraso);
    }

    /// <summary>Estado que corresponde a la fecha, sin modificar el contrato.</summary>
    public EstadoContrato EstadoAl(DateOnly hoy)
    {
        if (Estado == EstadoContrato.Vigente && hoy > VencimientoActual)
        {
            return hoy > VencimientoActual.AddDays(ReglasLegales.DiasAntesDeRemate)
                ? EstadoContrato.HabilitadoParaRemate
                : EstadoContrato.Vencido;
        }

        if (Estado == EstadoContrato.Vencido && hoy > VencimientoActual.AddDays(ReglasLegales.DiasAntesDeRemate))
        {
            return EstadoContrato.HabilitadoParaRemate;
        }

        return Estado;
    }

    /// <summary>Lo usa el job diario de vencimientos. Devuelve true si el estado cambió.</summary>
    public bool ActualizarEstado(DateOnly hoy)
    {
        var nuevo = EstadoAl(hoy);
        if (nuevo == Estado)
        {
            return false;
        }

        Estado = nuevo;
        return true;
    }

    public bool EsOperableAl(DateOnly hoy) => EstadosOperables.Contains(EstadoAl(hoy));

    /// <summary>
    /// Renovación: el cliente paga intereses y cargos (no capital) y el contrato sigue con un nuevo vencimiento.
    /// Si renueva con atraso, el nuevo período empieza donde terminan los períodos de mora que pagó.
    /// </summary>
    public Result<Liquidacion> Renovar(DateOnly hoy, string usuario)
    {
        ActualizarEstado(hoy);
        if (!EstadosOperables.Contains(Estado))
        {
            return ContratoErrores.NoOperable(Estado);
        }

        var liquidacion = Liquidar(hoy);

        InicioPeriodoActual = VencimientoActual.AddDays(liquidacion.PeriodosMora * ReglasLegales.DiasPorPeriodo);
        VencimientoActual = InicioPeriodoActual.AddDays(PlazoDias);
        TasacionCobrada = true;
        Renovaciones++;
        Estado = EstadoContrato.Vigente;

        Registrar(new ContratoRenovado(
            Id, NumeroComprobante, Moneda, liquidacion.InteresesYCargos, VencimientoActual, usuario));

        return liquidacion;
    }

    /// <summary>
    /// Rescate: el cliente paga capital, intereses y cargos, y retira su prenda.
    /// Se permite hasta que se publica el aviso de remate (Ley 2283/03, art. 9).
    /// </summary>
    public Result<Liquidacion> Rescatar(DateOnly hoy, string usuario)
    {
        ActualizarEstado(hoy);
        if (!EstadosOperables.Contains(Estado))
        {
            return ContratoErrores.NoOperable(Estado);
        }

        var liquidacion = Liquidar(hoy);

        Estado = EstadoContrato.Rescatado;
        FechaCierre = hoy;
        TasacionCobrada = true;

        Registrar(new ContratoRescatado(
            Id, NumeroComprobante, Moneda, liquidacion.Capital, liquidacion.InteresesYCargos, usuario));

        return liquidacion;
    }

    /// <summary>
    /// Registra la publicación del aviso de remate. Desde ese momento el cliente ya no puede rescatar.
    /// Simplificación conservadora: se exige que ya hayan pasado los 60 días, aunque la ley solo exige ese plazo para el remate.
    /// </summary>
    public Result RegistrarAvisoRemate(DateOnly fechaPublicacion, DateOnly hoy)
    {
        ActualizarEstado(hoy);

        if (Estado != EstadoContrato.HabilitadoParaRemate)
        {
            return ContratoErrores.NoHabilitadoParaRemate;
        }

        if (fechaPublicacion > hoy)
        {
            return ContratoErrores.FechaAvisoFutura;
        }

        Estado = EstadoContrato.AvisoRematePublicado;
        FechaAvisoRemate = fechaPublicacion;
        return Result.Success();
    }

    private decimal Redondear(decimal monto) => MonedaExtensions.Redondear(Moneda, monto);
}
