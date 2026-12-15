using Exteriores.Plataforma.Domain.Planes;
using Exteriores.Plataforma.Domain.Seguridad;
using Exteriores.Plataforma.Domain.Tenants;
using Exteriores.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace Exteriores.Plataforma.Application.Abstractions;

/// <summary>Acceso a datos del módulo para los casos de uso (lo implementa Infrastructure).</summary>
public interface IPlataformaDbContext
{
    DbSet<Plan> Planes { get; }
    DbSet<Tenant> Tenants { get; }
    DbSet<Usuario> Usuarios { get; }
    DbSet<Rol> Roles { get; }
    DbSet<Permiso> Permisos { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<Invitacion> Invitaciones { get; }

    /// <summary>Bitácora de auditoría, solo para consultar (la escribe el interceptor).</summary>
    IQueryable<RegistroAuditoria> Auditoria { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
