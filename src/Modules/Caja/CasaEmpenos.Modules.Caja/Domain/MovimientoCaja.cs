using CasaEmpenos.Shared.Domain;

namespace CasaEmpenos.Modules.Caja.Domain;

public enum TipoMovimiento
{
    Ingreso,
    Egreso,
}

public sealed class MovimientoCaja
{
    private MovimientoCaja()
    {
    }

    public Guid Id { get; private set; }
    public DateTimeOffset RegistradoEn { get; private set; }
    public TipoMovimiento Tipo { get; private set; }
    public string Concepto { get; private set; } = default!;
    public Moneda Moneda { get; private set; }
    public decimal Monto { get; private set; }

    /// <summary>Contrato que originó el movimiento, si corresponde.</summary>
    public Guid? ContratoId { get; private set; }

    /// <summary>Id del evento que lo originó: deja trazabilidad desde la caja hasta la operación.</summary>
    public Guid? EventoOrigenId { get; private set; }

    public string Usuario { get; private set; } = default!;

    public static MovimientoCaja Registrar(
        TipoMovimiento tipo,
        string concepto,
        Moneda moneda,
        decimal monto,
        Guid? contratoId,
        Guid? eventoOrigenId,
        string usuario,
        DateTimeOffset ahora)
    {
        if (monto <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(monto), "El monto de un movimiento debe ser positivo.");
        }

        return new MovimientoCaja
        {
            Id = Guid.CreateVersion7(),
            RegistradoEn = ahora,
            Tipo = tipo,
            Concepto = concepto,
            Moneda = moneda,
            Monto = moneda.Redondear(monto),
            ContratoId = contratoId,
            EventoOrigenId = eventoOrigenId,
            Usuario = usuario,
        };
    }
}
