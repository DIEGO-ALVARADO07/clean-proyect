using Exteriores.Plataforma.Domain.Seguridad;
using Exteriores.Plataforma.Domain.Tenants;
using Exteriores.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Exteriores.Plataforma.Infrastructure.Persistence.Configurations;

internal sealed class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("usuarios", t =>
        {
            t.HasCheckConstraint("ck_usuarios_estado", "estado IN ('invitado','activo','bloqueado','inactivo')");
            // Solo el Super Admin puede no tener empresa.
            t.HasCheckConstraint("ck_usuarios_tenant", "es_super_admin OR tenant_id IS NOT NULL");
            t.HasCheckConstraint("ck_usuarios_idioma", $"idioma IN {Idiomas.Check}");
        });

        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id).ValueGeneratedNever();
        builder.Property(u => u.Nombre).HasMaxLength(120).IsRequired();
        builder.Property(u => u.Email).HasMaxLength(150).IsRequired();
        builder.HasIndex(u => u.Email).IsUnique();
        builder.Property(u => u.Telefono).HasMaxLength(20);
        builder.Property(u => u.PasswordHash).HasMaxLength(255);
        builder.Property(u => u.Idioma).HasMaxLength(2).IsRequired();
        builder.Property(u => u.Estado).ComoTexto();

        builder.HasOne<Tenant>().WithMany().HasForeignKey(u => u.TenantId).OnDelete(DeleteBehavior.Restrict);

        builder.OwnsMany(u => u.Roles, roles =>
        {
            roles.ToTable("usuario_roles");
            roles.WithOwner().HasForeignKey("UsuarioId");
            roles.Property<Guid>("UsuarioId");
            roles.HasKey("UsuarioId", nameof(UsuarioRol.RolId));
            roles.HasOne<Rol>().WithMany().HasForeignKey(r => r.RolId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Navigation(u => u.Roles).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(u => u.DomainEvents);
    }
}
