using System.Reflection;
using CasaEmpenos.Modules.Caja;
using CasaEmpenos.Modules.Clientes;
using CasaEmpenos.Modules.Contratos;
using CasaEmpenos.Modules.Ventas;
using NetArchTest.Rules;

namespace CasaEmpenos.ArchitectureTests;

/// <summary>
/// Hacen cumplir los límites del monolito modular: si alguien referencia los internos de otro módulo,
/// el build de CI falla.
/// </summary>
public class LimitesDeModulosTests
{
    private static readonly Dictionary<string, Assembly> Modulos = new()
    {
        ["Clientes"] = typeof(ClientesModule).Assembly,
        ["Contratos"] = typeof(ContratosModule).Assembly,
        ["Caja"] = typeof(CajaModule).Assembly,
        ["Ventas"] = typeof(VentasModule).Assembly,
    };

    public static TheoryData<string> NombresDeModulos => new(Modulos.Keys);

    [Theory]
    [MemberData(nameof(NombresDeModulos))]
    public void Un_modulo_solo_conoce_los_contratos_publicos_de_los_demas(string modulo)
    {
        var internosDeOtros = Modulos.Keys
            .Where(otro => otro != modulo)
            .SelectMany(otro => new[]
            {
                $"CasaEmpenos.Modules.{otro}.Domain",
                $"CasaEmpenos.Modules.{otro}.Features",
                $"CasaEmpenos.Modules.{otro}.Infrastructure",
                $"CasaEmpenos.Modules.{otro}.EventHandlers",
            })
            .ToArray();

        var resultado = Types.InAssembly(Modulos[modulo])
            .ShouldNot()
            .HaveDependencyOnAny(internosDeOtros)
            .GetResult();

        Assert.True(resultado.IsSuccessful, Describir(resultado));
    }

    [Theory]
    [MemberData(nameof(NombresDeModulos))]
    public void El_dominio_no_depende_de_infraestructura(string modulo)
    {
        var resultado = Types.InAssembly(Modulos[modulo])
            .That()
            .ResideInNamespace($"CasaEmpenos.Modules.{modulo}.Domain")
            .ShouldNot()
            .HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Npgsql", "FluentValidation")
            .GetResult();

        Assert.True(resultado.IsSuccessful, Describir(resultado));
    }

    [Theory]
    [MemberData(nameof(NombresDeModulos))]
    public void Los_DbContext_son_internos_al_modulo(string modulo)
    {
        var publicos = Modulos[modulo].GetTypes()
            .Where(t => t.IsPublic && t.IsSubclassOf(typeof(Microsoft.EntityFrameworkCore.DbContext)))
            .Select(t => t.FullName)
            .ToList();

        Assert.Empty(publicos);
    }

    private static string Describir(TestResult resultado) =>
        resultado.IsSuccessful
            ? string.Empty
            : "Tipos que rompen la regla: " + string.Join(", ", resultado.FailingTypeNames ?? []);
}
