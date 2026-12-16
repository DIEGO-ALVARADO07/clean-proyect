using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Exteriores.Clientes.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Clientes, contactos, propiedades, vínculos cliente-propiedad, superficies y notas, con llave
    /// foránea a tenants y Row Level Security en cada tabla. Se aplica después de las migraciones
    /// de Plataforma (tabla tenants y funciones app_tenant_actual / app_es_bypass).
    /// </summary>
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "clientes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    nombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    empresa = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    fuente = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    direccion_facturacion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    notas = table.Column<string>(type: "text", nullable: true),
                    etiquetas = table.Column<List<string>>(type: "text[]", nullable: false),
                    activo = table.Column<bool>(type: "boolean", nullable: false),
                    creado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_clientes", x => x.id);
                    table.CheckConstraint("ck_clientes_fuente", "fuente IN ('otro','sitio_web','referido','google','redes_sociales','puerta_a_puerta','recurrente')");
                    table.CheckConstraint("ck_clientes_tipo", "tipo IN ('persona','empresa')");
                });

            migrationBuilder.CreateTable(
                name: "propiedades",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    direccion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    direccion2 = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ciudad = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    estado = table.Column<string>(type: "character(2)", fixedLength: true, maxLength: 2, nullable: false),
                    codigo_postal = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    latitud = table.Column<decimal>(type: "numeric(10,7)", precision: 10, scale: 7, nullable: true),
                    longitud = table.Column<decimal>(type: "numeric(10,7)", precision: 10, scale: 7, nullable: true),
                    tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    pisos = table.Column<int>(type: "integer", nullable: true),
                    zona_horaria = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    activa = table.Column<bool>(type: "boolean", nullable: false),
                    creado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_propiedades", x => x.id);
                    table.CheckConstraint("ck_propiedades_coordenadas", "(latitud IS NULL) = (longitud IS NULL)");
                    table.CheckConstraint("ck_propiedades_pisos", "pisos IS NULL OR pisos BETWEEN 1 AND 100");
                    table.CheckConstraint("ck_propiedades_tipo", "tipo IN ('residencial','comercial')");
                });

            migrationBuilder.CreateTable(
                name: "contactos_cliente",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    canal = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    valor = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    principal = table.Column<bool>(type: "boolean", nullable: false),
                    admite_sms = table.Column<bool>(type: "boolean", nullable: false),
                    etiqueta = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    cliente_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_contactos_cliente", x => x.id);
                    table.CheckConstraint("ck_contactos_cliente_canal", "canal IN ('correo','telefono')");
                    table.ForeignKey(
                        name: "fk_contactos_cliente_clientes_cliente_id",
                        column: x => x.cliente_id,
                        principalTable: "clientes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "clientes_propiedades",
                columns: table => new
                {
                    cliente_id = table.Column<Guid>(type: "uuid", nullable: false),
                    propiedad_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    rol = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    facturar_a = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_clientes_propiedades", x => new { x.propiedad_id, x.cliente_id });
                    table.CheckConstraint("ck_clientes_propiedades_rol", "rol IN ('dueno','administrador','inquilino')");
                    table.ForeignKey(
                        name: "fk_clientes_propiedades_clientes_cliente_id",
                        column: x => x.cliente_id,
                        principalTable: "clientes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_clientes_propiedades_propiedades_propiedad_id",
                        column: x => x.propiedad_id,
                        principalTable: "propiedades",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "notas_propiedad",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    texto = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    sensible = table.Column<bool>(type: "boolean", nullable: false),
                    propiedad_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_notas_propiedad", x => x.id);
                    table.CheckConstraint("ck_notas_propiedad_tipo", "tipo IN ('general','acceso','mascota','agua')");
                    table.ForeignKey(
                        name: "fk_notas_propiedad_propiedades_propiedad_id",
                        column: x => x.propiedad_id,
                        principalTable: "propiedades",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "superficies",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    material = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    medida = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    unidad = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    descripcion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    propiedad_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_superficies", x => x.id);
                    table.CheckConstraint("ck_superficies_medida", "medida IS NULL OR medida > 0");
                    table.CheckConstraint("ck_superficies_unidad", "unidad IN ('pie2','pie_lineal','unidad')");
                    table.ForeignKey(
                        name: "fk_superficies_propiedades_propiedad_id",
                        column: x => x.propiedad_id,
                        principalTable: "propiedades",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_clientes_etiquetas",
                table: "clientes",
                column: "etiquetas")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "ix_clientes_tenant_id_nombre",
                table: "clientes",
                columns: new[] { "tenant_id", "nombre" });

            migrationBuilder.CreateIndex(
                name: "ix_clientes_propiedades_cliente_id",
                table: "clientes_propiedades",
                column: "cliente_id");

            migrationBuilder.CreateIndex(
                name: "ix_contactos_cliente_cliente_id_canal_valor",
                table: "contactos_cliente",
                columns: new[] { "cliente_id", "canal", "valor" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_contactos_cliente_tenant_id_valor",
                table: "contactos_cliente",
                columns: new[] { "tenant_id", "valor" });

            migrationBuilder.CreateIndex(
                name: "ix_notas_propiedad_propiedad_id",
                table: "notas_propiedad",
                column: "propiedad_id");

            migrationBuilder.CreateIndex(
                name: "ix_propiedades_tenant_id_codigo_postal",
                table: "propiedades",
                columns: new[] { "tenant_id", "codigo_postal" });

            migrationBuilder.CreateIndex(
                name: "ix_propiedades_tenant_id_direccion",
                table: "propiedades",
                columns: new[] { "tenant_id", "direccion" });

            migrationBuilder.CreateIndex(
                name: "ix_superficies_propiedad_id",
                table: "superficies",
                column: "propiedad_id");

            // --- Escrito a mano (requiere las migraciones de Plataforma ya aplicadas) ---

            foreach (var tabla in Tablas)
            {
                // Llave foránea a la tabla de otro módulo: el modelo de EF Core de este módulo no la conoce.
                migrationBuilder.AddForeignKey(
                    name: $"fk_{tabla}_tenants_tenant_id",
                    table: tabla,
                    column: "tenant_id",
                    principalTable: "tenants",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);

                // Row Level Security: cada empresa ve y modifica solo sus filas.
                migrationBuilder.Sql($"""
                    ALTER TABLE {tabla} ENABLE ROW LEVEL SECURITY;
                    CREATE POLICY p_tenant ON {tabla}
                        USING      (app_es_bypass() OR tenant_id = app_tenant_actual())
                        WITH CHECK (app_es_bypass() OR tenant_id = app_tenant_actual());
                    """);
            }

            // Las tablas hijas comparten la empresa de su padre (protege contra mezclas por error de código).
            migrationBuilder.Sql("""
                CREATE UNIQUE INDEX ux_clientes_tenant_id_id ON clientes (tenant_id, id);
                CREATE UNIQUE INDEX ux_propiedades_tenant_id_id ON propiedades (tenant_id, id);
                ALTER TABLE contactos_cliente ADD CONSTRAINT fk_contactos_cliente_misma_empresa
                    FOREIGN KEY (tenant_id, cliente_id) REFERENCES clientes (tenant_id, id) ON DELETE CASCADE;
                ALTER TABLE clientes_propiedades ADD CONSTRAINT fk_clientes_propiedades_cliente_misma_empresa
                    FOREIGN KEY (tenant_id, cliente_id) REFERENCES clientes (tenant_id, id);
                ALTER TABLE clientes_propiedades ADD CONSTRAINT fk_clientes_propiedades_propiedad_misma_empresa
                    FOREIGN KEY (tenant_id, propiedad_id) REFERENCES propiedades (tenant_id, id) ON DELETE CASCADE;
                ALTER TABLE superficies ADD CONSTRAINT fk_superficies_misma_empresa
                    FOREIGN KEY (tenant_id, propiedad_id) REFERENCES propiedades (tenant_id, id) ON DELETE CASCADE;
                ALTER TABLE notas_propiedad ADD CONSTRAINT fk_notas_propiedad_misma_empresa
                    FOREIGN KEY (tenant_id, propiedad_id) REFERENCES propiedades (tenant_id, id) ON DELETE CASCADE;

                -- El historial de migraciones del módulo: la API solo lo lee.
                REVOKE INSERT, UPDATE, DELETE ON __ef_migraciones_clientes FROM exteriores_app;
                """);
        }

        private static readonly string[] Tablas =
            ["clientes", "contactos_cliente", "propiedades", "clientes_propiedades", "superficies", "notas_propiedad"];

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "clientes_propiedades");

            migrationBuilder.DropTable(
                name: "contactos_cliente");

            migrationBuilder.DropTable(
                name: "notas_propiedad");

            migrationBuilder.DropTable(
                name: "superficies");

            migrationBuilder.DropTable(
                name: "clientes");

            migrationBuilder.DropTable(
                name: "propiedades");
        }
    }
}
