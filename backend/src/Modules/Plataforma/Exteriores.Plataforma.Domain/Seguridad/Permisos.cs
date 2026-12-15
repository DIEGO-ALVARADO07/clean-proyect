namespace Exteriores.Plataforma.Domain.Seguridad;

/// <summary>
/// Códigos de permiso que usa el código para autorizar. Se guardan en la tabla permisos con Id
/// fijo. Los números no se reutilizan: un permiso retirado deja su número libre para siempre.
/// </summary>
public static class Permisos
{
    public const string UsuariosGestionar = "usuarios.gestionar";
    public const string EmpresaConfigurar = "empresa.configurar";
    public const string AuditoriaVer = "auditoria.ver";
    public const string ClientesVer = "clientes.ver";
    public const string ClientesGestionar = "clientes.gestionar";
    public const string ProspectosGestionar = "prospectos.gestionar";
    public const string SitioGestionar = "sitio.gestionar";
    public const string TarifasVer = "tarifas.ver";
    public const string TarifasGestionar = "tarifas.gestionar";
    public const string CotizacionesGestionar = "cotizaciones.gestionar";
    public const string AgendaVer = "agenda.ver";
    public const string AgendaGestionar = "agenda.gestionar";
    public const string CampoEjecutar = "campo.ejecutar";
    public const string FacturasGestionar = "facturas.gestionar";
    public const string PagosRegistrar = "pagos.registrar";
    public const string FinanzasVer = "finanzas.ver";
    public const string ComunicacionesConfigurar = "comunicaciones.configurar";

    /// <summary>Catálogo: (número fijo para el Id, código, módulo, descripción).</summary>
    public static readonly IReadOnlyList<(int Numero, string Codigo, string Modulo, string Descripcion)> Catalogo =
    [
        (1, UsuariosGestionar, "Plataforma", "Invitar, editar y bloquear usuarios de la empresa"),
        (2, EmpresaConfigurar, "Plataforma", "Configurar los datos y reglas de la empresa"),
        (3, AuditoriaVer, "Auditoria", "Consultar la bitácora de auditoría"),
        (4, ClientesVer, "Clientes", "Consultar clientes y propiedades"),
        (5, ClientesGestionar, "Clientes", "Crear, editar e importar clientes y propiedades"),
        (6, ProspectosGestionar, "Presencia", "Atender y convertir prospectos"),
        (7, SitioGestionar, "Presencia", "Editar la página pública, la galería y el widget"),
        (8, TarifasVer, "Tarifas", "Consultar el Price Book"),
        (9, TarifasGestionar, "Tarifas", "Crear y cambiar servicios, precios e impuestos"),
        (10, CotizacionesGestionar, "Cotizaciones", "Crear, enviar y seguir cotizaciones"),
        (11, AgendaVer, "Trabajos", "Ver la agenda de todas las cuadrillas"),
        (12, AgendaGestionar, "Trabajos", "Crear trabajos, agendar y reasignar visitas"),
        (13, CampoEjecutar, "Campo", "Ejecutar sus visitas: fotos, checklist y cierre"),
        (14, FacturasGestionar, "Facturacion", "Crear, enviar y anular facturas"),
        (15, PagosRegistrar, "Facturacion", "Registrar pagos"),
        (16, FinanzasVer, "Reportes", "Ver ingresos, cartera y márgenes"),
        (17, ComunicacionesConfigurar, "Comunicaciones", "Plantillas de mensajes, SMS y reseñas"),
    ];

    /// <summary>Permisos del rol base OFICINA (atiende clientes, cotiza, agenda y factura).</summary>
    public static readonly IReadOnlyList<string> DeOficina =
    [
        ClientesVer, ClientesGestionar, ProspectosGestionar, TarifasVer, CotizacionesGestionar,
        AgendaVer, AgendaGestionar, FacturasGestionar, PagosRegistrar,
    ];

    /// <summary>Permisos del rol base TÉCNICO (solo sus visitas). El DUEÑO tiene todos.</summary>
    public static readonly IReadOnlyList<string> DeTecnico = [CampoEjecutar];

    public static Guid IdDe(int numero) => new($"00000000-0000-7000-8002-{numero:D12}");
}
