using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;

namespace CasaEmpenos.Api.Auth;

internal static class AuthEndpoints
{
    public sealed record LoginRequest(string Email, string Password);

    public sealed record UsuarioActualDto(string Id, string Email, string NombreCompleto, IReadOnlyList<string> Roles);

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Autenticación");

        // Único endpoint de negocio sin sesión: el sistema es de uso interno.
        group.MapPost("/login", Login)
            .AllowAnonymous()
            .RequireRateLimiting(AuthSetup.PoliticaLimiteLogin)
            .WithName("Login")
            .WithSummary("Inicia sesión y emite la cookie httpOnly");

        group.MapPost("/logout", Logout)
            .RequireAuthorization()
            .WithName("Logout");

        group.MapGet("/me", Me)
            .RequireAuthorization()
            .WithName("UsuarioActual")
            .WithSummary("Usuario de la sesión y sus roles");

        return app;
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> Login(
        LoginRequest request,
        SignInManager<Usuario> signInManager)
    {
        var result = await signInManager.PasswordSignInAsync(
            request.Email, request.Password, isPersistent: true, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            return TypedResults.NoContent();
        }

        return TypedResults.Problem(
            title: result.IsLockedOut ? "Usuario bloqueado temporalmente" : "Credenciales inválidas",
            statusCode: StatusCodes.Status401Unauthorized);
    }

    private static async Task<NoContent> Logout(SignInManager<Usuario> signInManager)
    {
        await signInManager.SignOutAsync();
        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<UsuarioActualDto>, UnauthorizedHttpResult>> Me(
        ClaimsPrincipal principal,
        UserManager<Usuario> userManager)
    {
        var usuario = await userManager.GetUserAsync(principal);
        if (usuario is null)
        {
            return TypedResults.Unauthorized();
        }

        var roles = await userManager.GetRolesAsync(usuario);
        return TypedResults.Ok(new UsuarioActualDto(usuario.Id, usuario.Email!, usuario.NombreCompleto, roles.ToList()));
    }
}
