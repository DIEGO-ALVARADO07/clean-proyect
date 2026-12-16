using Exteriores.Clientes.Domain;
using Exteriores.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Exteriores.Clientes.Infrastructure.Persistence;

// La llave foránea de cada tabla a tenants (tabla de Plataforma) y las políticas de Row Level
// Security se crean a mano en la migración: cada módulo tiene su propio modelo y no conoce las
// entidades de los demás.

internal sealed class ClienteConfiguration : IEntityTypeConfiguration<Cliente>
{
    public void Configure(EntityTypeBuilder<Cliente> builder)
    {
        builder.ToTable("clientes", t =>
        {
            t.HasCheckConstraint("ck_clientes_tipo", "tipo IN ('persona','empresa')");
            t.HasCheckConstraint("ck_clientes_fuente",
                "fuente IN ('otro','sitio_web','referido','google','redes_sociales','puerta_a_puerta','recurrente')");
        });

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Tipo).ComoTexto();
        builder.Property(c => c.Nombre).HasMaxLength(Cliente.MaxNombre).IsRequired();
        builder.Property(c => c.Empresa).HasMaxLength(Cliente.MaxEmpresa);
        builder.Property(c => c.Fuente).ComoTexto();
        builder.Property(c => c.DireccionFacturacion).HasMaxLength(Cliente.MaxDireccion);
        builder.Property(c => c.Notas);
        builder.Property(c => c.Etiquetas).HasColumnType("text[]");

        builder.HasIndex(c => new { c.TenantId, c.Nombre });
        builder.HasIndex(c => c.Etiquetas).HasMethod("gin");

        builder.OwnsMany(c => c.Contactos, contactos =>
        {
            contactos.ToTable("contactos_cliente", t =>
                t.HasCheckConstraint("ck_contactos_cliente_canal", "canal IN ('correo','telefono')"));
            contactos.WithOwner().HasForeignKey("ClienteId");
            contactos.Property<Guid>("ClienteId");
            contactos.HasKey(k => k.Id);
            contactos.Property(k => k.Id).ValueGeneratedNever();
            contactos.Property(k => k.Canal).ComoTexto();
            contactos.Property(k => k.Valor).HasMaxLength(ContactoCliente.MaxValor).IsRequired();
            contactos.Property(k => k.Etiqueta).HasMaxLength(ContactoCliente.MaxEtiqueta);
            contactos.HasIndex(k => new { k.TenantId, k.Valor });
            contactos.HasIndex("ClienteId", nameof(ContactoCliente.Canal), nameof(ContactoCliente.Valor)).IsUnique();
        });
        builder.Navigation(c => c.Contactos).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(c => c.DomainEvents);
    }
}

internal sealed class PropiedadConfiguration : IEntityTypeConfiguration<Propiedad>
{
    public void Configure(EntityTypeBuilder<Propiedad> builder)
    {
        builder.ToTable("propiedades", t =>
        {
            t.HasCheckConstraint("ck_propiedades_tipo", "tipo IN ('residencial','comercial')");
            t.HasCheckConstraint("ck_propiedades_pisos", "pisos IS NULL OR pisos BETWEEN 1 AND 100");
            t.HasCheckConstraint("ck_propiedades_coordenadas", "(latitud IS NULL) = (longitud IS NULL)");
        });

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.Direccion).HasMaxLength(Propiedad.MaxDireccion).IsRequired();
        builder.Property(p => p.Direccion2).HasMaxLength(Propiedad.MaxDireccion);
        builder.Property(p => p.Ciudad).HasMaxLength(Propiedad.MaxCiudad).IsRequired();
        builder.Property(p => p.Estado).HasMaxLength(2).IsFixedLength().IsRequired();
        builder.Property(p => p.CodigoPostal).HasMaxLength(Propiedad.MaxCodigoPostal).IsRequired();
        builder.Property(p => p.Latitud).HasPrecision(10, 7);
        builder.Property(p => p.Longitud).HasPrecision(10, 7);
        builder.Property(p => p.Tipo).ComoTexto();
        builder.Property(p => p.ZonaHoraria).HasMaxLength(Propiedad.MaxZona);

        builder.HasIndex(p => new { p.TenantId, p.Direccion });
        builder.HasIndex(p => new { p.TenantId, p.CodigoPostal });

        builder.OwnsMany(p => p.Clientes, vinculos =>
        {
            vinculos.ToTable("clientes_propiedades", t =>
                t.HasCheckConstraint("ck_clientes_propiedades_rol", "rol IN ('dueno','administrador','inquilino')"));
            vinculos.WithOwner().HasForeignKey("PropiedadId");
            vinculos.Property<Guid>("PropiedadId");
            vinculos.HasKey("PropiedadId", nameof(ClientePropiedad.ClienteId));
            vinculos.Property(v => v.Rol).ComoTexto();
            vinculos.HasOne<Cliente>().WithMany().HasForeignKey(v => v.ClienteId).OnDelete(DeleteBehavior.Restrict);
            vinculos.HasIndex(v => v.ClienteId);
        });
        builder.Navigation(p => p.Clientes).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany(p => p.Superficies, superficies =>
        {
            superficies.ToTable("superficies", t =>
            {
                t.HasCheckConstraint("ck_superficies_unidad", "unidad IN ('pie2','pie_lineal','unidad')");
                t.HasCheckConstraint("ck_superficies_medida", "medida IS NULL OR medida > 0");
            });
            superficies.WithOwner().HasForeignKey("PropiedadId");
            superficies.Property<Guid>("PropiedadId");
            superficies.HasKey(s => s.Id);
            superficies.Property(s => s.Id).ValueGeneratedNever();
            superficies.Property(s => s.Tipo).ComoTexto();
            superficies.Property(s => s.Material).HasMaxLength(20).HasConversion(
                m => m == null ? null : System.Text.Json.JsonNamingPolicy.SnakeCaseLower.ConvertName(m.Value.ToString()),
                s => s == null ? null : Enum.Parse<MaterialSuperficie>(s.Replace("_", "", StringComparison.Ordinal), true));
            superficies.Property(s => s.Medida).HasPrecision(12, 2);
            superficies.Property(s => s.Unidad).ComoTexto();
            superficies.Property(s => s.Descripcion).HasMaxLength(Superficie.MaxDescripcion);
        });
        builder.Navigation(p => p.Superficies).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany(p => p.Notas, notas =>
        {
            notas.ToTable("notas_propiedad", t =>
                t.HasCheckConstraint("ck_notas_propiedad_tipo", "tipo IN ('general','acceso','mascota','agua')"));
            notas.WithOwner().HasForeignKey("PropiedadId");
            notas.Property<Guid>("PropiedadId");
            notas.HasKey(n => n.Id);
            notas.Property(n => n.Id).ValueGeneratedNever();
            notas.Property(n => n.Tipo).ComoTexto();
            notas.Property(n => n.Texto).HasMaxLength(NotaPropiedad.MaxTexto).IsRequired();
        });
        builder.Navigation(p => p.Notas).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(p => p.DomainEvents);
    }
}
