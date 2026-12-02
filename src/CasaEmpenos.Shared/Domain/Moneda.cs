namespace CasaEmpenos.Shared.Domain;

public enum Moneda
{
    PYG,
    USD,
}

public static class MonedaExtensions
{
    /// <summary>El guaraní no tiene decimales; el dólar se redondea a centavos.</summary>
    public static decimal Redondear(this Moneda moneda, decimal monto) => moneda switch
    {
        Moneda.PYG => Math.Round(monto, 0, MidpointRounding.AwayFromZero),
        _ => Math.Round(monto, 2, MidpointRounding.AwayFromZero),
    };
}
