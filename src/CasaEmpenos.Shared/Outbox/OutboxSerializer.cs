using System.Text.Json;
using System.Text.Json.Serialization;
using CasaEmpenos.Shared.Events;

namespace CasaEmpenos.Shared.Outbox;

public static class OutboxSerializer
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>"Namespace.Tipo, Ensamblado": estable entre versiones del ensamblado.</summary>
    public static string TypeName(Type type) => $"{type.FullName}, {type.Assembly.GetName().Name}";

    public static string Serialize(IIntegrationEvent evento) =>
        JsonSerializer.Serialize(evento, evento.GetType(), Options);

    public static IIntegrationEvent Deserialize(string typeName, string content)
    {
        var type = Type.GetType(typeName, throwOnError: true)!;
        return JsonSerializer.Deserialize(content, type, Options) as IIntegrationEvent
            ?? throw new InvalidOperationException($"No se pudo deserializar el evento {typeName}.");
    }
}
