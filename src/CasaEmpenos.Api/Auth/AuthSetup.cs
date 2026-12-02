using System.Security.Claims;
using System.Threading.RateLimiting;
using CasaEmpenos.Shared.Auth;
using CasaEmpenos.Shared.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;

namespace CasaEmpenos.Api.Auth;

internal static class AuthSetup
{
    public const string CookieName = "ce_session";
    public const string PoliticaLimiteLogin = "login";

    public static IServiceCollection AddAuth(this IServiceCollection services, IWebHostEnvironment environment)
    {
        services.AddModuleDbContext<AuthDbContext>(AuthDbContext.Schema);

        services.AddDataProtection()
            .SetApplicationName("casa-empenos")
            .PersistKeysToDbContext<AuthDbContext>();

        services
            .AddIdentity<Usuario, IdentityRole>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
            })
            .AddEntityFrameworkStores<AuthDbContext>();

        // Cookie httpOnly: el front en Vercel la recibe a través de sus rewrites (/api/* → esta API),
        // así el navegador la ve como cookie de su propio dominio y no hay que lidiar con CORS ni con tokens en localStorage.
        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = CookieName;
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = environment.IsDevelopment()
                ? CookieSecurePolicy.SameAsRequest
                : CookieSecurePolicy.Always;
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.SlidingExpiration = true;

            // Es una API: 401/403 en lugar de redirigir a una página de login.
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });

        services.AddAuthorizationBuilder()
            // Denegar por defecto: un endpoint nuevo exige sesión aunque alguien olvide RequireAuthorization.
            // Solo el login y el health check se marcan explícitamente con AllowAnonymous.
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(Politicas.Tasar, policy => policy.RequireRole(Roles.Admin, Roles.Tasador))
            .AddPolicy(Politicas.OperarCaja, policy => policy.RequireRole(Roles.Admin, Roles.Cajero))
            .AddPolicy(Politicas.Administrar, policy => policy.RequireRole(Roles.Admin));

        // Límite de intentos de login por IP: complementa el bloqueo por usuario de Identity
        // y frena la fuerza bruta contra cuentas que no existen.
        // La IP real llega por X-Forwarded-For (UseForwardedHeaders va antes que UseRateLimiter).
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(PoliticaLimiteLogin, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "sin-ip",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                    }));
        });

        services.AddHttpContextAccessor();
        services.AddScoped<IUsuarioActual, UsuarioActual>();
        services.AddScoped<IModuleSeeder, UsuariosDemoSeeder>();

        return services;
    }
}

internal sealed class UsuarioActual(IHttpContextAccessor accessor) : IUsuarioActual
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public string Id => Principal?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "sistema";

    public string Nombre => Principal?.Identity?.Name ?? "sistema";
}
