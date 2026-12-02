namespace CasaEmpenos.Shared.Auth;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Cajero = "Cajero";
    public const string Tasador = "Tasador";

    public static readonly string[] Todos = [Admin, Cajero, Tasador];
}

/// <summary>Políticas de autorización. Se registran en el host y las usan los endpoints de los módulos.</summary>
public static class Politicas
{
    /// <summary>Tasar prendas y abrir contratos.</summary>
    public const string Tasar = nameof(Tasar);

    /// <summary>Mover dinero: renovaciones, rescates y caja.</summary>
    public const string OperarCaja = nameof(OperarCaja);

    /// <summary>Acciones administrativas: avisos de remate, publicar artículos en venta.</summary>
    public const string Administrar = nameof(Administrar);
}

/// <summary>Usuario autenticado del request actual, para auditoría ("quién hizo qué").</summary>
public interface IUsuarioActual
{
    string Id { get; }
    string Nombre { get; }
}
