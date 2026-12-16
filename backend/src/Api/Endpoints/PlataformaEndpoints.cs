using Exteriores.Api.Seguridad;
using Exteriores.Plataforma.Application.Auditoria;
using Exteriores.Plataforma.Application.Tenants;
using Exteriores.Plataforma.Application.Usuarios;
using Exteriores.Plataforma.Domain.Seguridad;
using Exteriores.SharedKernel.Application;

namespace Exteriores.Api.Endpoints;

internal static class PlataformaEndpoints
{
    public sealed record CrearEmpresaRequest(
        string NombreComercial,
        string? RazonSocial,
        string? Ein,
        string? EstadoEeuu,
        string? EmailContacto,
        string? TelefonoContacto,
        string? ZonaHoraria,
        string? Idioma,
        string? PlanCodigo,
        string DuenoNombre,
        string DuenoEmail,
        string DuenoPassword);

    public sealed record InvitarUsuarioRequest(string Nombre, string Email, string Rol, string? Idioma);

    public static IEndpointRouteBuilder MapPlataformaEndpoints(this IEndpointRouteBuilder app)
    {
        var admin = app.MapGroup("/api/v1/admin").WithTags("Super Admin").RequireSuperAdmin();

        admin.MapGet("/empresas", async (ListarEmpresasHandler handler, CancellationToken ct) => Results.Ok(await handler.HandleAsync(ct)))
            .WithSummary("Empresas de la plataforma con su plan, estado y número de usuarios");

        admin.MapPost("/empresas", async (CrearEmpresaRequest r, CrearEmpresaHandler handler, CancellationToken ct) =>
            {
                var result = await handler.HandleAsync(new CrearEmpresaCommand(
                    r.NombreComercial, r.RazonSocial, r.Ein, r.EstadoEeuu, r.EmailContacto, r.TelefonoContacto,
                    r.ZonaHoraria, r.Idioma, r.PlanCodigo, r.DuenoNombre, r.DuenoEmail, r.DuenoPassword), ct);
                return result.IsSuccess
                    ? Results.Created($"/api/v1/admin/empresas/{result.Value.TenantId}", result.Value)
                    : result.Error!.ToProblem();
            })
            .WithSummary("Crear una empresa con su usuario Dueño (RF-PLT-01)");

        admin.MapPost("/empresas/{id:guid}/suspender", async (Guid id, CambiarEstadoEmpresaHandler handler, CancellationToken ct) =>
                Responder(await handler.HandleAsync(id, activa: false, ct)))
            .WithSummary("Suspender una empresa: nadie inicia sesión y los datos se conservan (RF-PLT-02)");

        admin.MapPost("/empresas/{id:guid}/reactivar", async (Guid id, CambiarEstadoEmpresaHandler handler, CancellationToken ct) =>
                Responder(await handler.HandleAsync(id, activa: true, ct)))
            .WithSummary("Reactivar una empresa suspendida");

        admin.MapGet("/auditoria", async (Guid? tenantId, DateTimeOffset? desde, DateTimeOffset? hasta, Guid? usuarioId,
                string? entidad, Guid? entidadId, string? accion, int? pagina, int? tamano, ConsultarAuditoriaHandler handler,
                CancellationToken ct) =>
                Results.Ok(await handler.HandleAsync(
                    new AuditoriaQuery(desde, hasta, usuarioId, entidad, entidadId, accion, tenantId, pagina, tamano), ct)))
            .WithSummary("Bitácora de todas las empresas (o de una) para soporte");

        var usuarios = app.MapGroup("/api/v1/usuarios").WithTags("Usuarios");

        usuarios.MapGet("", async (ListarUsuariosHandler handler, CancellationToken ct) => Results.Ok(await handler.HandleAsync(ct)))
            .RequirePermiso(Permisos.UsuariosGestionar)
            .WithSummary("Usuarios de la empresa");

        usuarios.MapPost("/invitaciones", async (InvitarUsuarioRequest r, InvitarUsuarioHandler handler, CancellationToken ct) =>
                Responder(await handler.HandleAsync(new InvitarUsuarioCommand(r.Nombre, r.Email, r.Rol, r.Idioma), ct)))
            .RequirePermiso(Permisos.UsuariosGestionar)
            .WithSummary("Invitar a un usuario de OFICINA o TECNICO; recibe un enlace por correo (RF-PLT-04)");

        app.MapGet("/api/v1/auditoria", async (DateTimeOffset? desde, DateTimeOffset? hasta, Guid? usuarioId, string? entidad,
                Guid? entidadId, string? accion, int? pagina, int? tamano, ConsultarAuditoriaHandler handler, CancellationToken ct) =>
                Results.Ok(await handler.HandleAsync(
                    new AuditoriaQuery(desde, hasta, usuarioId, entidad, entidadId, accion, null, pagina, tamano), ct)))
            .WithTags("Auditoría")
            .RequirePermiso(Permisos.AuditoriaVer)
            .WithSummary("Bitácora de la empresa: quién hizo qué, cuándo, desde qué IP y con qué valores (RF-AUD-01)");

        return app;
    }

    private static IResult Responder<T>(Result<T> result) =>
        result.IsSuccess ? Results.Ok(result.Value) : result.Error!.ToProblem();
}
