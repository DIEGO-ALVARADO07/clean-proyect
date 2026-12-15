using System.Security.Claims;
using Exteriores.Api.Seguridad;
using Exteriores.Plataforma.Application.Auth;
using Exteriores.Plataforma.Application.Usuarios;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Exteriores.Api.Endpoints;

internal static class AuthEndpoints
{
    public const string LoginRateLimitPolicy = "login";

    public sealed record LoginRequest(string Email, string Password);
    public sealed record RefreshRequest(string RefreshToken);
    public sealed record AceptarInvitacionRequest(string Token, string Password);
    public sealed record IdiomaRequest(string Idioma);
    public sealed record UsuarioActualResponse(
        Guid Id, string Nombre, string Email, Guid? TenantId, string Idioma, IEnumerable<string> Roles, IEnumerable<string> Permisos);

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/auth").WithTags("Autenticación");

        group.MapPost("/login", async (LoginRequest request, HttpContext http, LoginHandler handler, CancellationToken ct) =>
            {
                var result = await handler.HandleAsync(
                    new LoginCommand(request.Email, request.Password, Ip(http), UserAgent(http)), ct);
                return result.IsSuccess ? Results.Ok(result.Value) : result.Error!.ToProblem();
            })
            .AllowAnonymous()
            .RequireRateLimiting(LoginRateLimitPolicy)
            .WithSummary("Iniciar sesión con correo y contraseña");

        group.MapPost("/refresh", async (RefreshRequest request, HttpContext http, RefreshHandler handler, CancellationToken ct) =>
            {
                var result = await handler.HandleAsync(
                    new RefreshCommand(request.RefreshToken, Ip(http), UserAgent(http)), ct);
                return result.IsSuccess ? Results.Ok(result.Value) : result.Error!.ToProblem();
            })
            .AllowAnonymous()
            .RequireRateLimiting(LoginRateLimitPolicy)
            .WithSummary("Renovar la sesión (rota el token de renovación)");

        group.MapPost("/logout", async (RefreshRequest request, LogoutHandler handler, CancellationToken ct) =>
            {
                await handler.HandleAsync(request.RefreshToken, ct);
                return Results.NoContent();
            })
            .AllowAnonymous()
            .WithSummary("Cerrar sesión (revoca el token de renovación)");

        group.MapGet("/yo", (ClaimsPrincipal user) => Results.Ok(new UsuarioActualResponse(
                Guid.Parse(user.FindFirstValue(JwtRegisteredClaimNames.Sub)!),
                user.FindFirstValue(JwtRegisteredClaimNames.Name) ?? string.Empty,
                user.FindFirstValue(JwtRegisteredClaimNames.Email) ?? string.Empty,
                Guid.TryParse(user.FindFirstValue(HttpTenantContext.TenantClaim), out var t) ? t : null,
                user.FindFirstValue(JwtTokenService.IdiomaClaim) ?? "en",
                user.FindAll("role").Select(c => c.Value),
                user.FindAll(JwtTokenService.PermisoClaim).Select(c => c.Value))))
            .RequireAuthorization()
            .WithSummary("Datos del usuario de la sesión actual");

        group.MapPost("/aceptar-invitacion", async (AceptarInvitacionRequest request, AceptarInvitacionHandler handler, CancellationToken ct) =>
            {
                var result = await handler.HandleAsync(new AceptarInvitacionCommand(request.Token, request.Password), ct);
                return result.IsSuccess ? Results.NoContent() : result.Error!.ToProblem();
            })
            .AllowAnonymous()
            .RequireRateLimiting(LoginRateLimitPolicy)
            .WithSummary("El invitado crea su contraseña con el enlace del correo (RF-PLT-04)");

        group.MapPut("/yo/idioma", async (IdiomaRequest request, CambiarIdiomaHandler handler, CancellationToken ct) =>
            {
                var result = await handler.HandleAsync(request.Idioma, ct);
                return result.IsSuccess ? Results.Ok(new { idioma = result.Value }) : result.Error!.ToProblem();
            })
            .RequireAuthorization()
            .WithSummary("Cambiar el idioma de la interfaz: en o es (RF-PLT-06)");

        return app;
    }

    private static string? Ip(HttpContext http) => http.Connection.RemoteIpAddress?.ToString();

    private static string? UserAgent(HttpContext http) => http.Request.Headers.UserAgent.ToString() is { Length: > 0 } ua ? ua : null;
}
