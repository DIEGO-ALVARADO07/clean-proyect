using System.Net;
using Exteriores.Plataforma.Application.Abstractions;
using Exteriores.Plataforma.Application.Auth;
using Exteriores.Plataforma.Domain.Seguridad;
using Exteriores.Plataforma.Domain.Tenants;
using Exteriores.SharedKernel.Application;
using Exteriores.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace Exteriores.Plataforma.Application.Usuarios;

public sealed record UsuarioDto(
    Guid Id, Guid? TenantId, string Nombre, string Email, string Idioma, EstadoUsuario Estado,
    IReadOnlyList<string> Roles, DateTimeOffset? UltimoAcceso);

public sealed record InvitarUsuarioCommand(string Nombre, string Email, string Rol, string? Idioma);

public sealed record AceptarInvitacionCommand(string Token, string Password);

internal static class UsuariosErrores
{
    public static readonly AppError SinEmpresa =
        AppError.Forbidden("empresa.sin_empresa", "Esta operación la hace un usuario de una empresa.");

    public static readonly AppError SinUsuario =
        AppError.Unauthorized("empresa.sin_usuario", "No se pudo identificar al usuario de la sesión.");

    public static readonly AppError InvitacionInvalida =
        AppError.Validation("invitacion.invalida", "La invitación no es válida, ya se usó o venció. Pide una nueva.");
}

/// <summary>Usuarios de la empresa de la sesión (el filtro de empresa y RLS dejan fuera a los demás).</summary>
public sealed class ListarUsuariosHandler(IPlataformaDbContext db)
{
    public async Task<List<UsuarioDto>> HandleAsync(CancellationToken ct)
    {
        var usuarios = await db.Usuarios.AsNoTracking().OrderBy(u => u.Nombre).ToListAsync(ct);
        var roles = await db.Roles.AsNoTracking().ToDictionaryAsync(r => r.Id, r => r.Codigo, ct);
        return [.. usuarios.Select(u => new UsuarioDto(
            u.Id, u.TenantId, u.Nombre, u.Email, u.Idioma, u.Estado,
            [.. u.Roles.Select(r => roles.GetValueOrDefault(r.RolId, "?"))], u.UltimoAcceso))];
    }
}

/// <summary>
/// RF-PLT-04: el Dueño invita a un usuario de oficina o a un técnico. El usuario queda "invitado"
/// y recibe por correo un enlace de un solo uso (7 días) para crear su contraseña.
/// </summary>
public sealed class InvitarUsuarioHandler(
    IPlataformaDbContext db, ITenantContext tenant, IUsuarioActual actual, ITokenService tokens,
    IEmailSender correo, IEnlacesApp enlaces, TimeProvider clock)
{
    public async Task<Result<UsuarioDto>> HandleAsync(InvitarUsuarioCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (tenant.TenantId is not { } tenantId) return Result.Failure<UsuarioDto>(UsuariosErrores.SinEmpresa);

        if (Rol.IdBaseAsignable(command.Rol) is not { } rolId)
            return Result.Failure<UsuarioDto>(AppError.Validation("usuario.rol", "El rol debe ser OFICINA o TECNICO."));

        string email;
        try { email = Usuario.NormalizarEmail(command.Email); }
        catch (DomainException ex) { return Result.Failure<UsuarioDto>(AppError.Validation("usuario.email", ex.Message)); }

        // El correo es único en toda la plataforma: se busca fuera del filtro de empresa, sin revelar de quién es.
        bool enUso;
        using (tenant.ElevarAccesoSistema())
            enUso = await db.Usuarios.AnyAsync(u => u.Email == email, ct);
        if (enUso) return Result.Failure<UsuarioDto>(AppError.Conflict("usuario.email_en_uso", "Ya existe un usuario con ese correo."));

        var empresa = await db.Tenants.AsNoTracking().FirstAsync(t => t.Id == tenantId, ct);
        var ahora = clock.GetUtcNow();
        Usuario usuario;
        try { usuario = Usuario.Invitar(tenantId, command.Nombre, email, rolId, command.Idioma ?? empresa.IdiomaDefecto, ahora); }
        catch (DomainException ex) { return Result.Failure<UsuarioDto>(AppError.Validation("usuario.datos", ex.Message)); }

        var token = tokens.GenerateRefreshToken();
        db.Usuarios.Add(usuario);
        db.Invitaciones.Add(Invitacion.Crear(tenantId, usuario.Id, tokens.HashRefreshToken(token), actual.UsuarioId, ahora));
        await db.SaveChangesAsync(ct);

        await correo.EnviarAsync(CorreoInvitacion(usuario, empresa.NombreComercial, enlaces.AceptarInvitacion(token)), ct);

        return Result.Success(new UsuarioDto(usuario.Id, usuario.TenantId, usuario.Nombre, usuario.Email, usuario.Idioma,
            usuario.Estado, [command.Rol.Trim().ToUpperInvariant()], null));
    }

    private static CorreoSaliente CorreoInvitacion(Usuario usuario, string empresa, Uri enlace)
    {
        var nombre = WebUtility.HtmlEncode(usuario.Nombre);
        var empresaHtml = WebUtility.HtmlEncode(empresa);
        var dias = (int)Invitacion.Vigencia.TotalDays;
        return usuario.Idioma == Idiomas.Espanol
            ? new CorreoSaliente(usuario.Email, $"{empresa} te invitó a su cuenta",
                $"<p>Hola {nombre}:</p><p>{empresaHtml} te invitó a su cuenta. Crea tu contraseña aquí:</p><p><a href=\"{enlace}\">Crear mi contraseña</a></p><p>El enlace vence en {dias} días.</p>",
                $"Hola {usuario.Nombre}: {empresa} te invitó a su cuenta. Crea tu contraseña en {enlace} (vence en {dias} días).")
            : new CorreoSaliente(usuario.Email, $"{empresa} invited you to their account",
                $"<p>Hi {nombre},</p><p>{empresaHtml} invited you to their account. Create your password here:</p><p><a href=\"{enlace}\">Create my password</a></p><p>This link expires in {dias} days.</p>",
                $"Hi {usuario.Nombre}, {empresa} invited you to their account. Create your password at {enlace} (expires in {dias} days).");
    }
}

/// <summary>El invitado crea su contraseña con el enlace del correo y queda activo (sin sesión: operación elevada).</summary>
public sealed class AceptarInvitacionHandler(
    IPlataformaDbContext db, ITenantContext tenant, ITokenService tokens, IPasswordHasher hasher, TimeProvider clock)
{
    public async Task<Result<bool>> HandleAsync(AceptarInvitacionCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (string.IsNullOrWhiteSpace(command.Token)) return Result.Failure<bool>(UsuariosErrores.InvitacionInvalida);
        if (PasswordPolicy.Validar(command.Password) is { } errorPassword) return Result.Failure<bool>(errorPassword);

        using var acceso = tenant.ElevarAccesoSistema();
        var hash = tokens.HashRefreshToken(command.Token);
        var ahora = clock.GetUtcNow();
        var invitacion = await db.Invitaciones.FirstOrDefaultAsync(i => i.TokenHash == hash, ct);
        if (invitacion is null || !invitacion.EstaVigente(ahora)) return Result.Failure<bool>(UsuariosErrores.InvitacionInvalida);

        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == invitacion.UsuarioId, ct);
        if (usuario is null || usuario.Estado != EstadoUsuario.Invitado) return Result.Failure<bool>(UsuariosErrores.InvitacionInvalida);

        usuario.AceptarInvitacion(hasher.Hash(command.Password), ahora);
        invitacion.MarcarUsada(ahora);
        await db.SaveChangesAsync(ct);
        return Result.Success(true);
    }
}

/// <summary>RF-PLT-06: el usuario elige el idioma de su interfaz (vale desde su próximo inicio de sesión).</summary>
public sealed class CambiarIdiomaHandler(IPlataformaDbContext db, IUsuarioActual actual, TimeProvider clock)
{
    public async Task<Result<string>> HandleAsync(string idioma, CancellationToken ct)
    {
        if (actual.UsuarioId is not { } usuarioId) return Result.Failure<string>(UsuariosErrores.SinUsuario);
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == usuarioId, ct);
        if (usuario is null) return Result.Failure<string>(UsuariosErrores.SinUsuario);

        try { usuario.CambiarIdioma(idioma, clock.GetUtcNow()); }
        catch (DomainException ex) { return Result.Failure<string>(AppError.Validation("usuario.idioma", ex.Message)); }

        await db.SaveChangesAsync(ct);
        return Result.Success(usuario.Idioma);
    }
}
