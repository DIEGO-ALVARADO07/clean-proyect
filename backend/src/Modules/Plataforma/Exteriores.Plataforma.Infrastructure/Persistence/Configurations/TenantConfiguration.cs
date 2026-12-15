using Exteriores.Plataforma.Domain.Planes;
using Exteriores.Plataforma.Domain.Tenants;
using Exteriores.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Exteriores.Plataforma.Infrastructure.Persistence.Configurations;

internal sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("tenants", t =>
        {
            t.HasCheckConstraint("ck_tenants_estado", "estado IN ('activo','suspendido','cancelado')");
            t.HasCheckConstraint("ck_tenants_idioma_defecto", $"idioma_defecto IN {Idiomas.Check}");
            t.HasCheckConstraint("ck_tenants_estado_eeuu", "estado_eeuu IS NULL OR estado_eeuu ~ '^[A-Z]{2}$'");
        });

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.NombreComercial).HasMaxLength(150).IsRequired();
        builder.Property(t => t.RazonSocial).HasMaxLength(200);
        builder.Property(t => t.Ein).HasMaxLength(20);
        builder.Property(t => t.EstadoEeuu).HasMaxLength(2).IsFixedLength();
        builder.Property(t => t.EmailContacto).HasMaxLength(150);
        builder.Property(t => t.TelefonoContacto).HasMaxLength(20);
        builder.Property(t => t.ZonaHoraria).HasMaxLength(50).IsRequired();
        builder.Property(t => t.Moneda).HasMaxLength(3).IsFixedLength().IsRequired();
        builder.Property(t => t.IdiomaDefecto).HasMaxLength(2).IsRequired();
        builder.Property(t => t.Estado).ComoTexto();

        builder.HasOne<Plan>().WithMany().HasForeignKey(t => t.PlanId).OnDelete(DeleteBehavior.Restrict);
        builder.Ignore(t => t.DomainEvents);
    }
}
