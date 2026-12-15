using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Exteriores.Plataforma.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "permisos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    modulo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    descripcion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_permisos", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "planes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    nombre = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    precio_mensual = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    max_usuarios = table.Column<int>(type: "integer", nullable: true),
                    max_sms_mes = table.Column<int>(type: "integer", nullable: true),
                    activo = table.Column<bool>(type: "boolean", nullable: false),
                    creado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_planes", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tenants",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre_comercial = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    razon_social = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ein = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    estado_eeuu = table.Column<string>(type: "character(2)", fixedLength: true, maxLength: 2, nullable: true),
                    plan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    email_contacto = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    telefono_contacto = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    zona_horaria = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    moneda = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    idioma_defecto = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    fecha_vencimiento_plan = table.Column<DateOnly>(type: "date", nullable: true),
                    creado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    actualizado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tenants", x => x.id);
                    table.CheckConstraint("ck_tenants_estado", "estado IN ('activo','suspendido','cancelado')");
                    table.CheckConstraint("ck_tenants_estado_eeuu", "estado_eeuu IS NULL OR estado_eeuu ~ '^[A-Z]{2}$'");
                    table.CheckConstraint("ck_tenants_idioma_defecto", "idioma_defecto IN ('en','es')");
                    table.ForeignKey(
                        name: "fk_tenants_planes_plan_id",
                        column: x => x.plan_id,
                        principalTable: "planes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "consecutivos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo_documento = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    prefijo = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    siguiente_numero = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_consecutivos", x => x.id);
                    table.CheckConstraint("ck_consecutivos_siguiente_numero", "siguiente_numero > 0");
                    table.CheckConstraint("ck_consecutivos_tipo_documento", "tipo_documento IN ('cotizacion','trabajo','factura')");
                    table.ForeignKey(
                        name: "fk_consecutivos_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "roles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    codigo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    nombre = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    descripcion = table.Column<string>(type: "text", nullable: true),
                    es_sistema = table.Column<bool>(type: "boolean", nullable: false),
                    creado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_roles", x => x.id);
                    table.ForeignKey(
                        name: "fk_roles_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "usuarios",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    nombre = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    email = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    telefono = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    password_hash = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    es_super_admin = table.Column<bool>(type: "boolean", nullable: false),
                    idioma = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    intentos_fallidos = table.Column<int>(type: "integer", nullable: false),
                    bloqueado_hasta = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ultimo_acceso = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    creado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    actualizado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_usuarios", x => x.id);
                    table.CheckConstraint("ck_usuarios_estado", "estado IN ('invitado','activo','bloqueado','inactivo')");
                    table.CheckConstraint("ck_usuarios_idioma", "idioma IN ('en','es')");
                    table.CheckConstraint("ck_usuarios_tenant", "es_super_admin OR tenant_id IS NOT NULL");
                    table.ForeignKey(
                        name: "fk_usuarios_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "rol_permisos",
                columns: table => new
                {
                    permiso_id = table.Column<Guid>(type: "uuid", nullable: false),
                    rol_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rol_permisos", x => new { x.rol_id, x.permiso_id });
                    table.ForeignKey(
                        name: "fk_rol_permisos_permisos_permiso_id",
                        column: x => x.permiso_id,
                        principalTable: "permisos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rol_permisos_roles_rol_id",
                        column: x => x.rol_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "auditoria",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: true),
                    impersonado_por = table.Column<Guid>(type: "uuid", nullable: true),
                    accion = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    entidad = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    entidad_id = table.Column<Guid>(type: "uuid", nullable: true),
                    valores_anteriores = table.Column<string>(type: "jsonb", nullable: true),
                    valores_nuevos = table.Column<string>(type: "jsonb", nullable: true),
                    ip = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    fecha = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_auditoria", x => x.id);
                    table.ForeignKey(
                        name: "fk_auditoria_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_auditoria_usuarios_impersonado_por",
                        column: x => x.impersonado_por,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_auditoria_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "invitaciones",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    expira_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    usada_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    creada_por = table.Column<Guid>(type: "uuid", nullable: true),
                    creado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_invitaciones", x => x.id);
                    table.ForeignKey(
                        name: "fk_invitaciones_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_invitaciones_usuarios_creada_por",
                        column: x => x.creada_por,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_invitaciones_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "refresh_tokens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    expira_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    revocado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    reemplazado_por_id = table.Column<Guid>(type: "uuid", nullable: true),
                    ip = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    user_agent = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    creado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_refresh_tokens", x => x.id);
                    table.ForeignKey(
                        name: "fk_refresh_tokens_refresh_tokens_reemplazado_por_id",
                        column: x => x.reemplazado_por_id,
                        principalTable: "refresh_tokens",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_refresh_tokens_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "usuario_roles",
                columns: table => new
                {
                    rol_id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_usuario_roles", x => new { x.usuario_id, x.rol_id });
                    table.ForeignKey(
                        name: "fk_usuario_roles_roles_rol_id",
                        column: x => x.rol_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_usuario_roles_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "permisos",
                columns: new[] { "id", "codigo", "descripcion", "modulo" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-7000-8002-000000000001"), "usuarios.gestionar", "Invitar, editar y bloquear usuarios de la empresa", "Plataforma" },
                    { new Guid("00000000-0000-7000-8002-000000000002"), "empresa.configurar", "Configurar los datos y reglas de la empresa", "Plataforma" },
                    { new Guid("00000000-0000-7000-8002-000000000003"), "auditoria.ver", "Consultar la bitácora de auditoría", "Auditoria" },
                    { new Guid("00000000-0000-7000-8002-000000000004"), "clientes.ver", "Consultar clientes y propiedades", "Clientes" },
                    { new Guid("00000000-0000-7000-8002-000000000005"), "clientes.gestionar", "Crear, editar e importar clientes y propiedades", "Clientes" },
                    { new Guid("00000000-0000-7000-8002-000000000006"), "prospectos.gestionar", "Atender y convertir prospectos", "Presencia" },
                    { new Guid("00000000-0000-7000-8002-000000000007"), "sitio.gestionar", "Editar la página pública, la galería y el widget", "Presencia" },
                    { new Guid("00000000-0000-7000-8002-000000000008"), "tarifas.ver", "Consultar el Price Book", "Tarifas" },
                    { new Guid("00000000-0000-7000-8002-000000000009"), "tarifas.gestionar", "Crear y cambiar servicios, precios e impuestos", "Tarifas" },
                    { new Guid("00000000-0000-7000-8002-000000000010"), "cotizaciones.gestionar", "Crear, enviar y seguir cotizaciones", "Cotizaciones" },
                    { new Guid("00000000-0000-7000-8002-000000000011"), "agenda.ver", "Ver la agenda de todas las cuadrillas", "Trabajos" },
                    { new Guid("00000000-0000-7000-8002-000000000012"), "agenda.gestionar", "Crear trabajos, agendar y reasignar visitas", "Trabajos" },
                    { new Guid("00000000-0000-7000-8002-000000000013"), "campo.ejecutar", "Ejecutar sus visitas: fotos, checklist y cierre", "Campo" },
                    { new Guid("00000000-0000-7000-8002-000000000014"), "facturas.gestionar", "Crear, enviar y anular facturas", "Facturacion" },
                    { new Guid("00000000-0000-7000-8002-000000000015"), "pagos.registrar", "Registrar pagos", "Facturacion" },
                    { new Guid("00000000-0000-7000-8002-000000000016"), "finanzas.ver", "Ver ingresos, cartera y márgenes", "Reportes" },
                    { new Guid("00000000-0000-7000-8002-000000000017"), "comunicaciones.configurar", "Plantillas de mensajes, SMS y reseñas", "Comunicaciones" }
                });

            migrationBuilder.InsertData(
                table: "planes",
                columns: new[] { "id", "activo", "codigo", "creado_en", "max_sms_mes", "max_usuarios", "nombre", "precio_mensual" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-7000-8000-000000000001"), true, "STARTER", new DateTimeOffset(new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 500, 5, "Starter", 0m },
                    { new Guid("00000000-0000-7000-8000-000000000002"), true, "PRO", new DateTimeOffset(new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 3000, 20, "Pro", 0m }
                });

            migrationBuilder.InsertData(
                table: "roles",
                columns: new[] { "id", "codigo", "creado_en", "descripcion", "es_sistema", "nombre", "tenant_id" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-7000-8003-000000000001"), "DUENO", new DateTimeOffset(new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Acceso total a su empresa", true, "Dueño", null },
                    { new Guid("00000000-0000-7000-8003-000000000002"), "OFICINA", new DateTimeOffset(new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Atiende clientes, cotiza, agenda y factura; no configura la empresa ni ve finanzas", true, "Oficina", null },
                    { new Guid("00000000-0000-7000-8003-000000000003"), "TECNICO", new DateTimeOffset(new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Ejecuta sus visitas en campo", true, "Técnico", null }
                });

            migrationBuilder.InsertData(
                table: "rol_permisos",
                columns: new[] { "permiso_id", "rol_id" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-7000-8002-000000000001"), new Guid("00000000-0000-7000-8003-000000000001") },
                    { new Guid("00000000-0000-7000-8002-000000000002"), new Guid("00000000-0000-7000-8003-000000000001") },
                    { new Guid("00000000-0000-7000-8002-000000000003"), new Guid("00000000-0000-7000-8003-000000000001") },
                    { new Guid("00000000-0000-7000-8002-000000000004"), new Guid("00000000-0000-7000-8003-000000000001") },
                    { new Guid("00000000-0000-7000-8002-000000000005"), new Guid("00000000-0000-7000-8003-000000000001") },
                    { new Guid("00000000-0000-7000-8002-000000000006"), new Guid("00000000-0000-7000-8003-000000000001") },
                    { new Guid("00000000-0000-7000-8002-000000000007"), new Guid("00000000-0000-7000-8003-000000000001") },
                    { new Guid("00000000-0000-7000-8002-000000000008"), new Guid("00000000-0000-7000-8003-000000000001") },
                    { new Guid("00000000-0000-7000-8002-000000000009"), new Guid("00000000-0000-7000-8003-000000000001") },
                    { new Guid("00000000-0000-7000-8002-000000000010"), new Guid("00000000-0000-7000-8003-000000000001") },
                    { new Guid("00000000-0000-7000-8002-000000000011"), new Guid("00000000-0000-7000-8003-000000000001") },
                    { new Guid("00000000-0000-7000-8002-000000000012"), new Guid("00000000-0000-7000-8003-000000000001") },
                    { new Guid("00000000-0000-7000-8002-000000000013"), new Guid("00000000-0000-7000-8003-000000000001") },
                    { new Guid("00000000-0000-7000-8002-000000000014"), new Guid("00000000-0000-7000-8003-000000000001") },
                    { new Guid("00000000-0000-7000-8002-000000000015"), new Guid("00000000-0000-7000-8003-000000000001") },
                    { new Guid("00000000-0000-7000-8002-000000000016"), new Guid("00000000-0000-7000-8003-000000000001") },
                    { new Guid("00000000-0000-7000-8002-000000000017"), new Guid("00000000-0000-7000-8003-000000000001") },
                    { new Guid("00000000-0000-7000-8002-000000000004"), new Guid("00000000-0000-7000-8003-000000000002") },
                    { new Guid("00000000-0000-7000-8002-000000000005"), new Guid("00000000-0000-7000-8003-000000000002") },
                    { new Guid("00000000-0000-7000-8002-000000000006"), new Guid("00000000-0000-7000-8003-000000000002") },
                    { new Guid("00000000-0000-7000-8002-000000000008"), new Guid("00000000-0000-7000-8003-000000000002") },
                    { new Guid("00000000-0000-7000-8002-000000000010"), new Guid("00000000-0000-7000-8003-000000000002") },
                    { new Guid("00000000-0000-7000-8002-000000000011"), new Guid("00000000-0000-7000-8003-000000000002") },
                    { new Guid("00000000-0000-7000-8002-000000000012"), new Guid("00000000-0000-7000-8003-000000000002") },
                    { new Guid("00000000-0000-7000-8002-000000000014"), new Guid("00000000-0000-7000-8003-000000000002") },
                    { new Guid("00000000-0000-7000-8002-000000000015"), new Guid("00000000-0000-7000-8003-000000000002") },
                    { new Guid("00000000-0000-7000-8002-000000000013"), new Guid("00000000-0000-7000-8003-000000000003") }
                });

            migrationBuilder.CreateIndex(
                name: "ix_auditoria_entidad",
                table: "auditoria",
                columns: new[] { "tenant_id", "entidad", "entidad_id" });

            migrationBuilder.CreateIndex(
                name: "ix_auditoria_fecha",
                table: "auditoria",
                columns: new[] { "tenant_id", "fecha" });

            migrationBuilder.CreateIndex(
                name: "ix_auditoria_impersonado_por",
                table: "auditoria",
                column: "impersonado_por");

            migrationBuilder.CreateIndex(
                name: "ix_auditoria_usuario_id",
                table: "auditoria",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "ix_consecutivos_tenant_id_tipo_documento",
                table: "consecutivos",
                columns: new[] { "tenant_id", "tipo_documento" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_invitaciones_creada_por",
                table: "invitaciones",
                column: "creada_por");

            migrationBuilder.CreateIndex(
                name: "ix_invitaciones_tenant_id",
                table: "invitaciones",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_invitaciones_token_hash",
                table: "invitaciones",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_invitaciones_usuario_id",
                table: "invitaciones",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "ix_permisos_codigo",
                table: "permisos",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_planes_codigo",
                table: "planes",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_reemplazado_por_id",
                table: "refresh_tokens",
                column: "reemplazado_por_id");

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_token_hash",
                table: "refresh_tokens",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_usuario_id_revocado_en",
                table: "refresh_tokens",
                columns: new[] { "usuario_id", "revocado_en" });

            migrationBuilder.CreateIndex(
                name: "ix_rol_permisos_permiso_id",
                table: "rol_permisos",
                column: "permiso_id");

            migrationBuilder.CreateIndex(
                name: "ix_roles_tenant_id_codigo",
                table: "roles",
                columns: new[] { "tenant_id", "codigo" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "ix_tenants_plan_id",
                table: "tenants",
                column: "plan_id");

            migrationBuilder.CreateIndex(
                name: "ix_usuario_roles_rol_id",
                table: "usuario_roles",
                column: "rol_id");

            migrationBuilder.CreateIndex(
                name: "ix_usuarios_email",
                table: "usuarios",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_usuarios_tenant_id",
                table: "usuarios",
                column: "tenant_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "auditoria");

            migrationBuilder.DropTable(
                name: "consecutivos");

            migrationBuilder.DropTable(
                name: "invitaciones");

            migrationBuilder.DropTable(
                name: "refresh_tokens");

            migrationBuilder.DropTable(
                name: "rol_permisos");

            migrationBuilder.DropTable(
                name: "usuario_roles");

            migrationBuilder.DropTable(
                name: "permisos");

            migrationBuilder.DropTable(
                name: "roles");

            migrationBuilder.DropTable(
                name: "usuarios");

            migrationBuilder.DropTable(
                name: "tenants");

            migrationBuilder.DropTable(
                name: "planes");
        }
    }
}
