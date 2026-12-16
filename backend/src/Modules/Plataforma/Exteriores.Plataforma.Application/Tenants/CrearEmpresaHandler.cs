using Exteriores.Plataforma.Application.Abstractions;
using Exteriores.Plataforma.Application.Auth;
using Exteriores.Plataforma.Domain.Seguridad;
using Exteriores.Plataforma.Domain.Tenants;
using Exteriores.SharedKernel.Application;
using Exteriores.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace Exteriores.Plataforma.Application.Tenants;

public sealed record CrearEmpresaCommand(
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

public sealed record EmpresaCreada(Guid TenantId, Guid DuenoId);

/// <summary>
/// RF-PLT-01: el Super Admin da de alta una empresa con su usuario Dueño. (El registro por
/// autoservicio con prueba gratuita llega en la Fase 4, RF-PLT-07.)
/// </summary>
public sealed class CrearEmpresaHandler(IPlataformaDbContext db, IPasswordHasher hasher, TimeProvider clock)
{
    public const string PlanPorDefecto = "STARTER";

    public async Task<Result<EmpresaCreada>> HandleAsync(CrearEmpresaCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (PasswordPolicy.Validar(command.DuenoPassword) is { } errorPassword)
            return Result.Failure<EmpresaCreada>(errorPassword);

        string emailDueno;
        try { emailDueno = Usuario.NormalizarEmail(command.DuenoEmail); }
        catch (DomainException ex) { return Result.Failure<EmpresaCreada>(AppError.Validation("usuario.email", ex.Message)); }

        // Solo lo ejecuta el Super Admin, que ya ve todas las empresas (filtro y RLS).
        if (await db.Usuarios.AnyAsync(u => u.Email == emailDueno, ct))
            return Result.Failure<EmpresaCreada>(AppError.Conflict("usuario.email_en_uso", "Ya existe un usuario con ese correo."));

        var codigoPlan = (command.PlanCodigo ?? PlanPorDefecto).Trim().ToUpperInvariant();
        var plan = await db.Planes.FirstOrDefaultAsync(p => p.Codigo == codigoPlan && p.Activo, ct);
        if (plan is null)
            return Result.Failure<EmpresaCreada>(AppError.Validation("empresa.plan", $"El plan '{codigoPlan}' no existe."));

        try
        {
            var ahora = clock.GetUtcNow();
            var tenant = Tenant.Crear(command.NombreComercial, plan.Id, ahora, command.RazonSocial, command.Ein,
                command.EstadoEeuu, command.EmailContacto, command.TelefonoContacto, command.ZonaHoraria, command.Idioma);
            var dueno = Usuario.CrearDeEmpresa(tenant.Id, command.DuenoNombre, emailDueno,
                hasher.Hash(command.DuenoPassword), Rol.DuenoId, tenant.IdiomaDefecto, ahora);

            db.Tenants.Add(tenant);
            db.Usuarios.Add(dueno);
            await db.SaveChangesAsync(ct);

            return Result.Success(new EmpresaCreada(tenant.Id, dueno.Id));
        }
        catch (DomainException ex)
        {
            return Result.Failure<EmpresaCreada>(AppError.Validation("empresa.datos", ex.Message));
        }
    }
}

public sealed record EstadoEmpresaDto(Guid TenantId, EstadoTenant Estado);

/// <summary>RF-PLT-02: el Super Admin suspende o reactiva una empresa (los datos se conservan).</summary>
public sealed class CambiarEstadoEmpresaHandler(IPlataformaDbContext db, TimeProvider clock)
{
    public async Task<Result<EstadoEmpresaDto>> HandleAsync(Guid tenantId, bool activa, CancellationToken ct)
    {
        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, ct);
        if (tenant is null) return Result.Failure<EstadoEmpresaDto>(AppError.NotFound("empresa.no_encontrada", "La empresa no existe."));

        try
        {
            if (activa) tenant.Reactivar(clock.GetUtcNow());
            else tenant.Suspender(clock.GetUtcNow());
        }
        catch (DomainException ex)
        {
            return Result.Failure<EstadoEmpresaDto>(AppError.Conflict("empresa.estado", ex.Message));
        }

        await db.SaveChangesAsync(ct);
        return Result.Success(new EstadoEmpresaDto(tenant.Id, tenant.Estado));
    }
}

public sealed record EmpresaDto(
    Guid Id, string NombreComercial, string? EstadoEeuu, string ZonaHoraria, string Plan, EstadoTenant Estado,
    int Usuarios, DateTimeOffset CreadoEn);

/// <summary>Empresas de la plataforma para el Super Admin, las más recientes primero.</summary>
public sealed class ListarEmpresasHandler(IPlataformaDbContext db)
{
    public Task<List<EmpresaDto>> HandleAsync(CancellationToken ct) =>
        db.Tenants.AsNoTracking()
            .OrderByDescending(t => t.CreadoEn)
            .Select(t => new EmpresaDto(
                t.Id, t.NombreComercial, t.EstadoEeuu, t.ZonaHoraria,
                db.Planes.Where(p => p.Id == t.PlanId).Select(p => p.Codigo).First(),
                t.Estado,
                db.Usuarios.Count(u => u.TenantId == t.Id),
                t.CreadoEn))
            .ToListAsync(ct);
}
