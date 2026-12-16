using Exteriores.SharedKernel.Domain;

namespace Exteriores.Clientes.Domain;

/// <summary>Dirección y datos generales de una propiedad (los mismos al crear y al editar).</summary>
public sealed record DatosPropiedad(
    string Direccion,
    string Ciudad,
    string Estado,
    string CodigoPostal,
    string? Direccion2 = null,
    TipoPropiedad Tipo = TipoPropiedad.Residencial,
    int? Pisos = null,
    decimal? Latitud = null,
    decimal? Longitud = null,
    string? ZonaHoraria = null);

/// <param name="Id">null = superficie nueva; con valor = edita la existente.</param>
public sealed record DatosSuperficie(
    Guid? Id, TipoSuperficie Tipo, MaterialSuperficie? Material, decimal? Medida, UnidadMedida Unidad, string? Descripcion);

/// <param name="Id">null = nota nueva; con valor = edita la existente.</param>
public sealed record DatosNota(Guid? Id, TipoNota Tipo, string Texto, bool Sensible);

/// <summary>
/// RF-CRM-02 a RF-CRM-04: el lugar físico donde se trabaja, centro del modelo. Tiene uno o varios
/// clientes vinculados (uno de ellos recibe la factura), su ficha técnica de superficies medidas y
/// sus notas de acceso. Se archiva, no se borra.
/// </summary>
public sealed class Propiedad : AggregateRoot, ITenantEntity, IAuditable
{
    public const int MaxDireccion = 200;
    public const int MaxCiudad = 80;
    public const int MaxCodigoPostal = 10;
    public const int MaxZona = 50;
    public const int MaxPisos = 100;
    public const int MaxSuperficies = 50;
    public const int MaxNotas = 30;

    private readonly List<ClientePropiedad> _clientes = [];
    private readonly List<Superficie> _superficies = [];
    private readonly List<NotaPropiedad> _notas = [];

    public Guid TenantId { get; private set; }
    public string Direccion { get; private set; } = null!;
    public string? Direccion2 { get; private set; }
    public string Ciudad { get; private set; } = null!;
    public string Estado { get; private set; } = null!;
    public string CodigoPostal { get; private set; } = null!;
    public decimal? Latitud { get; private set; }
    public decimal? Longitud { get; private set; }
    public TipoPropiedad Tipo { get; private set; }
    public int? Pisos { get; private set; }

    /// <summary>Zona IANA de la propiedad; si falta se usa la de la empresa (RN-06).</summary>
    public string? ZonaHoraria { get; private set; }
    public bool Activa { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }

    public IReadOnlyList<ClientePropiedad> Clientes => _clientes;
    public IReadOnlyList<Superficie> Superficies => _superficies;
    public IReadOnlyList<NotaPropiedad> Notas => _notas;

    private Propiedad() { }

    /// <summary>Una propiedad nace vinculada a un cliente, que recibe sus facturas.</summary>
    public static Propiedad Crear(Guid tenantId, DatosPropiedad datos, Guid clienteId, RolEnPropiedad rol, DateTimeOffset ahora)
    {
        if (tenantId == Guid.Empty) throw new DomainException("La propiedad debe pertenecer a una empresa.");

        var propiedad = new Propiedad { TenantId = tenantId, Activa = true, CreadoEn = ahora };
        propiedad.Actualizar(datos);
        propiedad.VincularCliente(clienteId, rol, facturarA: true);
        return propiedad;
    }

    public void Actualizar(DatosPropiedad datos)
    {
        ArgumentNullException.ThrowIfNull(datos);
        if (!Enum.IsDefined(datos.Tipo)) throw new DomainException("El tipo de propiedad no es válido.");
        if (datos.Pisos is < 1 or > MaxPisos) throw new DomainException($"Los pisos deben estar entre 1 y {MaxPisos}.");
        if (datos.Latitud is null != datos.Longitud is null)
            throw new DomainException("La latitud y la longitud van juntas.");
        if (datos.Latitud is < -90 or > 90 || datos.Longitud is < -180 or > 180)
            throw new DomainException("Las coordenadas no son válidas.");

        var estado = Texto.Obligatorio(datos.Estado, 2, "El estado").ToUpperInvariant();
        if (!EstadosEeuu.Codigos.Contains(estado)) throw new DomainException($"El estado '{estado}' no existe en EE. UU.");

        var codigoPostal = Texto.Obligatorio(datos.CodigoPostal, MaxCodigoPostal, "El código postal");
        if (!CodigoPostalValido(codigoPostal))
            throw new DomainException("El código postal debe tener 5 dígitos (o 5+4, como 33101-1234).");

        var zona = Texto.Opcional(datos.ZonaHoraria, MaxZona, "La zona horaria");
        if (zona is not null && !FechaEmpresa.ZonaValida(zona)) throw new DomainException($"La zona horaria '{zona}' no existe.");

        Direccion = Texto.Obligatorio(datos.Direccion, MaxDireccion, "La dirección");
        Direccion2 = Texto.Opcional(datos.Direccion2, MaxDireccion, "La línea 2 de la dirección");
        Ciudad = Texto.Obligatorio(datos.Ciudad, MaxCiudad, "La ciudad");
        Estado = estado;
        CodigoPostal = codigoPostal;
        Latitud = datos.Latitud is { } lat ? Math.Round(lat, 7) : null;
        Longitud = datos.Longitud is { } lon ? Math.Round(lon, 7) : null;
        Tipo = datos.Tipo;
        Pisos = datos.Pisos;
        ZonaHoraria = zona;
    }

    public void Archivar() => Activa = false;

    public void Reactivar() => Activa = true;

    /// <summary>
    /// RF-CRM-03: vincula (o cambia el rol de) un cliente. Siempre hay exactamente un cliente al que
    /// se factura: si este se marca, deja de serlo el anterior.
    /// </summary>
    public void VincularCliente(Guid clienteId, RolEnPropiedad rol, bool facturarA)
    {
        if (clienteId == Guid.Empty) throw new DomainException("Falta el cliente.");
        if (!Enum.IsDefined(rol)) throw new DomainException("El rol del cliente en la propiedad no es válido.");

        var vinculo = _clientes.FirstOrDefault(v => v.ClienteId == clienteId);
        if (vinculo is null)
        {
            vinculo = new ClientePropiedad(TenantId, clienteId, rol);
            _clientes.Add(vinculo);
        }
        else
        {
            vinculo.CambiarRol(rol);
        }

        if (facturarA || !_clientes.Any(v => v.FacturarA))
            foreach (var v in _clientes) v.MarcarFacturarA(v == vinculo);
    }

    /// <summary>Quita un cliente. La propiedad no puede quedar sin clientes.</summary>
    public void DesvincularCliente(Guid clienteId)
    {
        var vinculo = _clientes.FirstOrDefault(v => v.ClienteId == clienteId)
            ?? throw new DomainException("Ese cliente no está vinculado a la propiedad.");
        if (_clientes.Count == 1) throw new DomainException("La propiedad debe tener al menos un cliente.");

        _clientes.Remove(vinculo);
        if (vinculo.FacturarA) _clientes[0].MarcarFacturarA(true);
    }

    /// <summary>
    /// RF-CRM-04: reemplaza la ficha técnica. Las superficies y notas con Id se editan, las que no
    /// tienen Id se crean y las que no vienen se eliminan.
    /// </summary>
    public void DefinirFichaTecnica(IReadOnlyList<DatosSuperficie> superficies, IReadOnlyList<DatosNota> notas)
    {
        ArgumentNullException.ThrowIfNull(superficies);
        ArgumentNullException.ThrowIfNull(notas);
        if (superficies.Count > MaxSuperficies) throw new DomainException($"Una propiedad admite máximo {MaxSuperficies} superficies.");
        if (notas.Count > MaxNotas) throw new DomainException($"Una propiedad admite máximo {MaxNotas} notas.");

        Sincronizar(_superficies, superficies, d => d.Id, d => Superficie.Crear(TenantId, d), (s, d) => s.Actualizar(d));
        Sincronizar(_notas, notas, d => d.Id, d => NotaPropiedad.Crear(TenantId, d), (n, d) => n.Actualizar(d));
    }

    private static void Sincronizar<TEntidad, TDatos>(
        List<TEntidad> actuales, IReadOnlyList<TDatos> datos, Func<TDatos, Guid?> id,
        Func<TDatos, TEntidad> crear, Action<TEntidad, TDatos> actualizar)
        where TEntidad : IConId
    {
        foreach (var d in datos)
            if (id(d) is { } existente && actuales.All(a => a.Id != existente))
                throw new DomainException("Uno de los elementos de la ficha técnica no pertenece a esta propiedad.");

        var conservar = datos.Select(id).Where(i => i is not null).ToHashSet();
        actuales.RemoveAll(a => !conservar.Contains(a.Id));

        foreach (var d in datos)
        {
            if (id(d) is { } existente) actualizar(actuales.First(a => a.Id == existente), d);
            else actuales.Add(crear(d));
        }
    }

    private static bool CodigoPostalValido(string codigo) =>
        codigo.Length switch
        {
            5 => codigo.All(char.IsAsciiDigit),
            10 => codigo[5] == '-' && codigo[..5].All(char.IsAsciiDigit) && codigo[6..].All(char.IsAsciiDigit),
            _ => false,
        };
}

public interface IConId
{
    Guid Id { get; }
}

/// <summary>RF-CRM-03: un cliente vinculado a una propiedad, con su rol.</summary>
public sealed class ClientePropiedad : IAuditable
{
    public Guid TenantId { get; private set; }
    public Guid ClienteId { get; private set; }
    public RolEnPropiedad Rol { get; private set; }

    /// <summary>A este cliente se le facturan los trabajos de la propiedad.</summary>
    public bool FacturarA { get; private set; }

    private ClientePropiedad() { }

    internal ClientePropiedad(Guid tenantId, Guid clienteId, RolEnPropiedad rol)
    {
        TenantId = tenantId;
        ClienteId = clienteId;
        Rol = rol;
    }

    internal void CambiarRol(RolEnPropiedad rol) => Rol = rol;

    internal void MarcarFacturarA(bool facturarA) => FacturarA = facturarA;
}

/// <summary>RF-CRM-04: una parte medida de la propiedad; alimenta el Price Book al cotizar.</summary>
public sealed class Superficie : IConId, IAuditable
{
    public const int MaxDescripcion = 200;
    public const decimal MaxMedida = 10_000_000m;

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public TipoSuperficie Tipo { get; private set; }
    public MaterialSuperficie? Material { get; private set; }
    public decimal? Medida { get; private set; }
    public UnidadMedida Unidad { get; private set; }
    public string? Descripcion { get; private set; }

    private Superficie() { }

    internal static Superficie Crear(Guid tenantId, DatosSuperficie datos)
    {
        var superficie = new Superficie { Id = Guid.CreateVersion7(), TenantId = tenantId };
        superficie.Actualizar(datos);
        return superficie;
    }

    internal void Actualizar(DatosSuperficie datos)
    {
        ArgumentNullException.ThrowIfNull(datos);
        if (!Enum.IsDefined(datos.Tipo)) throw new DomainException("El tipo de superficie no es válido.");
        if (datos.Material is { } m && !Enum.IsDefined(m)) throw new DomainException("El material no es válido.");
        if (!Enum.IsDefined(datos.Unidad)) throw new DomainException("La unidad de medida no es válida.");
        if (datos.Medida is <= 0 or > MaxMedida) throw new DomainException("La medida debe ser mayor que cero.");

        Tipo = datos.Tipo;
        Material = datos.Material;
        Medida = datos.Medida is { } medida ? Math.Round(medida, 2) : null;
        Unidad = datos.Unidad;
        Descripcion = Texto.Opcional(datos.Descripcion, MaxDescripcion, "La descripción de la superficie");
    }
}

/// <summary>
/// RF-CRM-04 / RF-CRM-08: nota de la propiedad. Las <see cref="Sensible">sensibles</see> (códigos
/// de portón, alarma) solo las ve quien gestiona clientes; el técnico las verá el día de su visita.
/// </summary>
public sealed class NotaPropiedad : IConId, IAuditable
{
    public const int MaxTexto = 1000;

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public TipoNota Tipo { get; private set; }
    public string Texto { get; private set; } = null!;
    public bool Sensible { get; private set; }

    private NotaPropiedad() { }

    internal static NotaPropiedad Crear(Guid tenantId, DatosNota datos)
    {
        var nota = new NotaPropiedad { Id = Guid.CreateVersion7(), TenantId = tenantId };
        nota.Actualizar(datos);
        return nota;
    }

    internal void Actualizar(DatosNota datos)
    {
        ArgumentNullException.ThrowIfNull(datos);
        if (!Enum.IsDefined(datos.Tipo)) throw new DomainException("El tipo de nota no es válido.");

        Tipo = datos.Tipo;
        Texto = SharedKernel.Domain.Texto.Obligatorio(datos.Texto, MaxTexto, "El texto de la nota");
        Sensible = datos.Sensible;
    }
}
