using System.ComponentModel.DataAnnotations.Schema;
using CasaEmpenos.Shared.Events;

namespace CasaEmpenos.Shared.Domain;

/// <summary>
/// Raíz de agregado. Además de su estado, acumula los eventos que generó una operación.
/// El interceptor de outbox los guarda en la misma transacción que el agregado,
/// así nunca queda un cambio guardado sin su evento (ni un evento sin su cambio).
/// </summary>
public abstract class AggregateRoot
{
    private readonly List<IIntegrationEvent> _eventos = [];

    [NotMapped]
    public IReadOnlyCollection<IIntegrationEvent> Eventos => _eventos.AsReadOnly();

    protected void Registrar(IIntegrationEvent evento) => _eventos.Add(evento);

    public void LimpiarEventos() => _eventos.Clear();
}
