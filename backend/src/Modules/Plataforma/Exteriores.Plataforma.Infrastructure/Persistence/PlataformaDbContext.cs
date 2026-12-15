using Exteriores.Plataforma.Application.Abstractions;
using Exteriores.Plataforma.Domain.Consecutivos;
using Exteriores.Plataforma.Domain.Planes;
using Exteriores.Plataforma.Domain.Seguridad;
using Exteriores.Plataforma.Domain.Tenants;
using Exteriores.SharedKernel.Application;
using Exteriores.SharedKernel.Domain;
using Exteriores.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Exteriores.Plataforma.Infrastructure.Persistence;

/// <summary>Tablas del módulo Plataforma: planes, empresas, seguridad, consecutivos y auditoría.</summary>
public sealed class PlataformaDbContext(DbContextOptions<PlataformaDbContext> options, ITenantContext tenantContext)
    : ModuleDbContext(options, tenantContext), IPlataformaDbContext
{
    public const string Modulo = "plataforma";

    public DbSet<Plan> Planes => Set<Plan>();
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<Permiso> Permisos => Set<Permiso>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Invitacion> Invitaciones => Set<Invitacion>();
    public DbSet<Consecutivo> Consecutivos => Set<Consecutivo>();
    public IQueryable<RegistroAuditoria> Auditoria => Set<RegistroAuditoria>().AsNoTracking();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Roles: los del sistema (sin empresa) los ven todos; los propios, solo su empresa.
        modelBuilder.Entity<Rol>().HasQueryFilter(TenantFilter,
            r => OmitirFiltroEmpresa || r.TenantId == null || (CurrentTenantId != null && r.TenantId == CurrentTenantId));

        // Una empresa solo puede leer su propio registro.
        modelBuilder.Entity<Tenant>().HasQueryFilter(TenantFilter,
            t => OmitirFiltroEmpresa || (CurrentTenantId != null && t.Id == CurrentTenantId));
    }
}
