using System.Text;
using Exteriores.SharedKernel.Domain;

namespace Exteriores.Clientes.Domain;

/// <summary>Datos editables de un cliente (los mismos al crear y al editar).</summary>
public sealed record DatosCliente(
    TipoCliente Tipo,
    string Nombre,
    string? Empresa = null,
    FuenteCliente Fuente = FuenteCliente.Otro,
    string? DireccionFacturacion = null,
    string? Notas = null,
    IReadOnlyList<string>? Etiquetas = null,
    IReadOnlyList<DatosContacto>? Contactos = null);

public sealed record DatosContacto(CanalContacto Canal, string Valor, bool Principal = false, bool AdmiteSms = false, string? Etiqueta = null);

/// <summary>
/// RF-CRM-01: quien contrata, persona o empresa. No se borra (conserva su historia de cotizaciones,
/// trabajos y facturas): se archiva.
/// </summary>
public sealed class Cliente : AggregateRoot, ITenantEntity, IAuditable
{
    public const int MaxNombre = 150;
    public const int MaxEmpresa = 150;
    public const int MaxDireccion = 300;
    public const int MaxNotas = 4000;
    public const int MaxEtiqueta = 30;
    public const int MaxEtiquetas = 10;
    public const int MaxContactos = 10;

    private readonly List<ContactoCliente> _contactos = [];

    public Guid TenantId { get; private set; }
    public TipoCliente Tipo { get; private set; }
    public string Nombre { get; private set; } = null!;
    public string? Empresa { get; private set; }
    public FuenteCliente Fuente { get; private set; }
    public string? DireccionFacturacion { get; private set; }
    public string? Notas { get; private set; }
    public List<string> Etiquetas { get; private set; } = [];
    public bool Activo { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }

    public IReadOnlyList<ContactoCliente> Contactos => _contactos;

    private Cliente() { }

    public static Cliente Crear(Guid tenantId, DatosCliente datos, DateTimeOffset ahora)
    {
        if (tenantId == Guid.Empty) throw new DomainException("El cliente debe pertenecer a una empresa.");

        var cliente = new Cliente { TenantId = tenantId, Activo = true, CreadoEn = ahora };
        cliente.Actualizar(datos);
        return cliente;
    }

    public void Actualizar(DatosCliente datos)
    {
        ArgumentNullException.ThrowIfNull(datos);
        if (!Enum.IsDefined(datos.Tipo)) throw new DomainException("El tipo de cliente no es válido.");
        if (!Enum.IsDefined(datos.Fuente)) throw new DomainException("La fuente del cliente no es válida.");

        Tipo = datos.Tipo;
        Nombre = Texto.Obligatorio(datos.Nombre, MaxNombre, "El nombre");
        Empresa = Texto.Opcional(datos.Empresa, MaxEmpresa, "La empresa");
        Fuente = datos.Fuente;
        DireccionFacturacion = Texto.Opcional(datos.DireccionFacturacion, MaxDireccion, "La dirección de facturación");
        Notas = Texto.Opcional(datos.Notas, MaxNotas, "Las notas");
        Etiquetas = LimpiarEtiquetas(datos.Etiquetas);
        DefinirContactos(datos.Contactos ?? []);
    }

    public void Archivar() => Activo = false;

    public void Reactivar() => Activo = true;

    /// <summary>
    /// Reemplaza los contactos. En cada canal queda exactamente un principal (si se marcan varios,
    /// gana el primero; si no se marca ninguno, el primero de ese canal).
    /// </summary>
    private void DefinirContactos(IReadOnlyList<DatosContacto> contactos)
    {
        if (contactos.Count > MaxContactos) throw new DomainException($"Un cliente admite máximo {MaxContactos} contactos.");

        var nuevos = new List<ContactoCliente>();
        foreach (var datos in contactos)
        {
            var contacto = ContactoCliente.Crear(TenantId, datos);
            if (nuevos.Any(c => c.Canal == contacto.Canal && c.Valor == contacto.Valor)) continue;
            nuevos.Add(contacto);
        }

        foreach (var canal in nuevos.Select(c => c.Canal).Distinct().ToList())
        {
            var delCanal = nuevos.Where(c => c.Canal == canal).ToList();
            var principal = delCanal.FirstOrDefault(c => c.Principal) ?? delCanal[0];
            foreach (var c in delCanal) c.MarcarPrincipal(c == principal);
        }

        // Los que no cambiaron conservan su fila (y no ensucian la bitácora).
        _contactos.RemoveAll(actual => !nuevos.Any(n => n.MismoQue(actual)));
        foreach (var nuevo in nuevos)
        {
            var actual = _contactos.FirstOrDefault(nuevo.MismoQue);
            if (actual is null) _contactos.Add(nuevo);
            else actual.CopiarDe(nuevo);
        }
    }

    private static List<string> LimpiarEtiquetas(IReadOnlyList<string>? etiquetas)
    {
        var limpias = new List<string>();
        foreach (var etiqueta in etiquetas ?? [])
        {
            var limpia = Texto.Opcional(etiqueta, MaxEtiqueta, "Cada etiqueta");
            if (limpia is null || limpias.Contains(limpia, StringComparer.OrdinalIgnoreCase)) continue;
            limpias.Add(limpia);
        }
        if (limpias.Count > MaxEtiquetas) throw new DomainException($"Un cliente admite máximo {MaxEtiquetas} etiquetas.");
        return limpias;
    }
}

/// <summary>
/// Correo o teléfono de un cliente. <see cref="AdmiteSms"/> es solo una preferencia: el permiso
/// legal para enviar SMS vive en los consentimientos (RN-05).
/// </summary>
public sealed class ContactoCliente : IAuditable
{
    public const int MaxValor = 150;
    public const int MaxEtiqueta = 30;

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public CanalContacto Canal { get; private set; }

    /// <summary>Correo en minúsculas o teléfono en formato E.164 (+13055551234).</summary>
    public string Valor { get; private set; } = null!;
    public bool Principal { get; private set; }
    public bool AdmiteSms { get; private set; }

    /// <summary>Texto libre: "Celular", "Oficina", "Esposa"...</summary>
    public string? Etiqueta { get; private set; }

    private ContactoCliente() { }

    internal static ContactoCliente Crear(Guid tenantId, DatosContacto datos)
    {
        ArgumentNullException.ThrowIfNull(datos);
        if (!Enum.IsDefined(datos.Canal)) throw new DomainException("El tipo de contacto no es válido.");

        return new ContactoCliente
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            Canal = datos.Canal,
            Valor = datos.Canal == CanalContacto.Correo ? Correo(datos.Valor) : Telefono(datos.Valor),
            Principal = datos.Principal,
            AdmiteSms = datos.Canal == CanalContacto.Telefono && datos.AdmiteSms,
            Etiqueta = Texto.Opcional(datos.Etiqueta, MaxEtiqueta, "La etiqueta del contacto"),
        };
    }

    internal bool MismoQue(ContactoCliente otro) => otro.Canal == Canal && otro.Valor == Valor;

    internal void MarcarPrincipal(bool principal) => Principal = principal;

    internal void CopiarDe(ContactoCliente otro)
    {
        Principal = otro.Principal;
        AdmiteSms = otro.AdmiteSms;
        Etiqueta = otro.Etiqueta;
    }

    public static string Correo(string? valor)
    {
        var limpio = Texto.Obligatorio(valor, MaxValor, "El correo").ToLowerInvariant();
        var arroba = limpio.IndexOf('@', StringComparison.Ordinal);
        if (arroba <= 0 || arroba != limpio.LastIndexOf('@') || !limpio[arroba..].Contains('.', StringComparison.Ordinal)
            || limpio.Any(char.IsWhiteSpace))
            throw new DomainException($"El correo '{limpio}' no es válido.");
        return limpio;
    }

    /// <summary>
    /// Teléfono en E.164. Diez dígitos se toman como número de EE. UU. (+1); los internacionales
    /// se escriben con "+" y el código de país.
    /// </summary>
    public static string Telefono(string? valor)
    {
        var limpio = Texto.Obligatorio(valor, MaxValor, "El teléfono");
        var digitos = new StringBuilder();
        foreach (var c in limpio)
            if (char.IsAsciiDigit(c)) digitos.Append(c);

        var internacional = limpio.StartsWith('+');
        var d = digitos.ToString();
        if (!internacional && d.Length == 10) return $"+1{d}";
        if (!internacional && d.Length == 11 && d[0] == '1') return $"+{d}";
        if (internacional && d.Length is >= 8 and <= 15) return $"+{d}";
        throw new DomainException($"El teléfono '{limpio}' no es válido: use 10 dígitos de EE. UU. o + y el código de país.");
    }
}
