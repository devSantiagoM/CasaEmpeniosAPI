using CasaEmpenos.Modules.Clientes.Domain;
using CasaEmpenos.Modules.Clientes.Infrastructure;
using CasaEmpenos.Shared.Auth;
using CasaEmpenos.Shared.Http;
using CasaEmpenos.Shared.Time;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace CasaEmpenos.Modules.Clientes.Features;

/// <summary>Vertical slice: request, validación, handler y endpoint en un solo lugar.</summary>
internal static class RegistrarCliente
{
    public sealed record Request(
        string Cedula,
        DateOnly CedulaFechaExpedicion,
        string Nombres,
        string Apellidos,
        string Domicilio,
        string? Telefono,
        string? Email,
        bool AceptaPoliticaPrivacidad);

    public sealed record Response(Guid Id);

    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(r => r.Cedula).NotEmpty().MaximumLength(20);
            RuleFor(r => r.Nombres).NotEmpty().MaximumLength(100);
            RuleFor(r => r.Apellidos).NotEmpty().MaximumLength(100);
            RuleFor(r => r.Domicilio).NotEmpty().MaximumLength(250);
            RuleFor(r => r.Telefono).MaximumLength(30);
            RuleFor(r => r.Email).EmailAddress().MaximumLength(150).When(r => !string.IsNullOrWhiteSpace(r.Email));
        }
    }

    public static void Map(IEndpointRouteBuilder group) =>
        group.MapPost("/", Handle)
            .WithValidation<Request>()
            .WithName(nameof(RegistrarCliente))
            .WithSummary("Registra un cliente")
            .Produces<Response>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

    private static async Task<IResult> Handle(
        Request request,
        ClientesDbContext db,
        ICalendario calendario,
        IUsuarioActual usuario,
        CancellationToken ct)
    {
        var cedula = Cliente.NormalizarCedula(request.Cedula);
        if (await db.Clientes.AnyAsync(c => c.Cedula == cedula, ct))
        {
            return ClienteErrores.CedulaDuplicada.ToProblem();
        }

        var resultado = Cliente.Registrar(
            request.Cedula,
            request.CedulaFechaExpedicion,
            request.Nombres,
            request.Apellidos,
            request.Domicilio,
            request.Telefono,
            request.Email,
            request.AceptaPoliticaPrivacidad,
            calendario.Hoy(),
            calendario.Ahora(),
            usuario.Nombre);

        if (resultado.IsFailure)
        {
            return resultado.Error!.ToProblem();
        }

        db.Clientes.Add(resultado.Value);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created($"/api/v1/clientes/{resultado.Value.Id}", new Response(resultado.Value.Id));
    }
}
