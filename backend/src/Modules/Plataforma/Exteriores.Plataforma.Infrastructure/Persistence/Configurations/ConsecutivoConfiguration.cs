using Exteriores.Plataforma.Domain.Consecutivos;
using Exteriores.Plataforma.Domain.Tenants;
using Exteriores.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Exteriores.Plataforma.Infrastructure.Persistence.Configurations;

internal sealed class ConsecutivoConfiguration : IEntityTypeConfiguration<Consecutivo>
{
    public void Configure(EntityTypeBuilder<Consecutivo> builder)
    {
        builder.ToTable("consecutivos", t =>
        {
            t.HasCheckConstraint("ck_consecutivos_tipo_documento", $"tipo_documento IN {TiposConsecutivo.Check}");
            t.HasCheckConstraint("ck_consecutivos_siguiente_numero", "siguiente_numero > 0");
        });
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.TipoDocumento).HasMaxLength(30).IsRequired();
        builder.Property(c => c.Prefijo).HasMaxLength(10).IsRequired();
        builder.HasOne<Tenant>().WithMany().HasForeignKey(c => c.TenantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(c => new { c.TenantId, c.TipoDocumento }).IsUnique();
    }
}
