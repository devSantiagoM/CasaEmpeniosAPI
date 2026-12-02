using CasaEmpenos.Shared.Domain;
using CasaEmpenos.Shared.Results;

namespace CasaEmpenos.Modules.Contratos.Domain;

public static class ContratoErrores
{
    public static readonly Error SinPrendas = Error.Validation(
        "contratos.sin_prendas", "El contrato debe tener al menos una prenda.");

    public static readonly Error CapitalInvalido = Error.Validation(
        "contratos.capital_invalido", "El capital debe ser mayor a cero.");

    public static readonly Error ValorTasacionInvalido = Error.Validation(
        "contratos.valor_tasacion_invalido", "Cada prenda debe tener un valor de tasación mayor a cero.");

    public static readonly Error CapitalSuperaTasacion = Error.BusinessRule(
        "contratos.capital_supera_tasacion", "El capital prestado no puede superar el valor de tasación de las prendas.");

    public static readonly Error PlazoInvalido = Error.BusinessRule(
        "contratos.plazo_invalido",
        $"El plazo debe ser de al menos {ReglasLegales.DiasPorPeriodo} días y múltiplo de {ReglasLegales.DiasPorPeriodo} (Ley 2283/03, art. 4).");

    public static readonly Error TasaInvalida = Error.Validation(
        "contratos.tasa_invalida", "La tasa de interés mensual debe ser mayor a cero.");

    public static readonly Error ConservacionExcedeLimite = Error.BusinessRule(
        "contratos.conservacion_excede_limite",
        "Las expensas de conservación no pueden superar el 50% de la tasa de interés (Ley 2283/03, art. 4).");

    public static readonly Error PunitorioExcedeLimite = Error.BusinessRule(
        "contratos.punitorio_excede_limite",
        "El interés punitorio no puede superar el 30% del interés moratorio (Ley 2339/03).");

    public static readonly Error GastoTasacionInvalido = Error.Validation(
        "contratos.gasto_tasacion_invalido", "El gasto de tasación no puede ser negativo.");

    public static readonly Error NoHabilitadoParaRemate = Error.BusinessRule(
        "contratos.no_habilitado_para_remate",
        $"Solo se puede publicar el aviso de remate pasados {ReglasLegales.DiasAntesDeRemate} días del vencimiento (Ley 2283/03, art. 9).");

    public static readonly Error FechaAvisoFutura = Error.Validation(
        "contratos.fecha_aviso_futura", "La fecha de publicación del aviso no puede ser futura.");

    public static Error TasaUsuraria(decimal tasaEfectivaAnual, decimal tope) => Error.BusinessRule(
        "contratos.tasa_usuraria",
        $"La tasa efectiva anual ({tasaEfectivaAnual:P2}) supera el tope publicado por el BCP ({tope:P2}).");

    public static Error SinTopeConfigurado(Moneda moneda, DateOnly fecha) => Error.BusinessRule(
        "contratos.sin_tope_configurado",
        $"No hay un tope de tasa configurado para {moneda} al {fecha:dd/MM/yyyy}.");

    public static Error NoOperable(EstadoContrato estado) => Error.BusinessRule(
        "contratos.no_operable",
        $"No se puede operar un contrato en estado {estado}.");

    public static Error NoEncontrado(Guid id) => Error.NotFound(
        "contratos.no_encontrado", $"No existe el contrato {id}.");

    public static Error ClienteNoEncontrado(Guid clienteId) => Error.NotFound(
        "contratos.cliente_no_encontrado", $"No existe el cliente {clienteId}.");
}
