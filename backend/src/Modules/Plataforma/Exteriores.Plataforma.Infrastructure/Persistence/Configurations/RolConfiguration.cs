using Exteriores.Plataforma.Domain.Seguridad;
using Exteriores.Plataforma.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Exteriores.Plataforma.Infrastructure.Persistence.Configurations;

internal sealed class RolConfiguration : IEntityTypeConfiguration<Rol>
{
    private static readonly DateTimeOffset Fecha = new(2026, 12, 14, 0, 0, 0, TimeSpan.Zero);

    public void Configure(EntityTypeBuilder<Rol> builder)
    {
        builder.ToTable("roles");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.Codigo).HasMaxLength(40).IsRequired();
        builder.Property(r => r.Nombre).HasMaxLength(80).IsRequired();
        builder.HasOne<Tenant>().WithMany().HasForeignKey(r => r.TenantId).OnDelete(DeleteBehavior.Restrict);

        // Código único por empresa; los roles del sistema (tenant_id NULL) tampoco se repiten.
        builder.HasIndex(r => new { r.TenantId, r.Codigo }).IsUnique().AreNullsDistinct(false);

        builder.OwnsMany(r => r.Permisos, permisos =>
        {
            permisos.ToTable("rol_permisos");
            permisos.WithOwner().HasForeignKey("RolId");
            permisos.Property<Guid>("RolId");
            permisos.HasKey("RolId", nameof(RolPermiso.PermisoId));
            permisos.HasOne<Permiso>().WithMany().HasForeignKey(p => p.PermisoId).OnDelete(DeleteBehavior.Restrict);

            permisos.HasData(
                Permisos.Catalogo.Select(p => (object)new { RolId = Rol.DuenoId, PermisoId = Permisos.IdDe(p.Numero) })
                    .Concat(DePermisos(Rol.OficinaId, Permisos.DeOficina))
                    .Concat(DePermisos(Rol.TecnicoId, Permisos.DeTecnico))
                    .ToArray());
        });
        builder.Navigation(r => r.Permisos).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(r => r.DomainEvents);

        builder.HasData(
            Rol.CrearDeSistema(Rol.DuenoId, Rol.CodigoDueno, "Dueño", "Acceso total a su empresa", Fecha),
            Rol.CrearDeSistema(Rol.OficinaId, Rol.CodigoOficina, "Oficina",
                "Atiende clientes, cotiza, agenda y factura; no configura la empresa ni ve finanzas", Fecha),
            Rol.CrearDeSistema(Rol.TecnicoId, Rol.CodigoTecnico, "Técnico", "Ejecuta sus visitas en campo", Fecha));
    }

    private static IEnumerable<object> DePermisos(Guid rolId, IReadOnlyList<string> codigos) =>
        Permisos.Catalogo.Where(p => codigos.Contains(p.Codigo))
            .Select(p => (object)new { RolId = rolId, PermisoId = Permisos.IdDe(p.Numero) });
}
