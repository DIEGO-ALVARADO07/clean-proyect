using Exteriores.Plataforma.Domain.Tenants;
using Exteriores.SharedKernel.Domain;

namespace Exteriores.Plataforma.Domain.Seguridad;

/// <summary>
/// Persona que inicia sesión. TenantId null solo para el Super Admin de la plataforma.
/// (Los clientes de las empresas NO son usuarios: acceden por enlaces seguros.)
/// </summary>
public sealed class Usuario : AggregateRoot, ITenantOptionalEntity, IAuditable
{
    /// <summary>Lo que cambia solo con iniciar sesión (último acceso, intentos) no va a la bitácora.</summary>
    private static readonly string[] CambiosDeSesion =
        [nameof(UltimoAcceso), nameof(IntentosFallidos), nameof(BloqueadoHasta), nameof(ActualizadoEn)];

    bool IAuditable.DebeAuditar(CambioAuditado cambio, IReadOnlyCollection<string> propiedadesModificadas) =>
        cambio != CambioAuditado.Modificado || propiedadesModificadas.Any(p => !CambiosDeSesion.Contains(p));

    /// <summary>RF-PLT-03: tras 5 intentos fallidos la cuenta se bloquea temporalmente.</summary>
    public const int MaxIntentosFallidos = 5;
    public static readonly TimeSpan DuracionBloqueo = TimeSpan.FromMinutes(15);

    private readonly List<UsuarioRol> _roles = [];

    public Guid? TenantId { get; private set; }
    public string Nombre { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string? Telefono { get; private set; }
    public string? PasswordHash { get; private set; }
    public bool EsSuperAdmin { get; private set; }

    /// <summary>RF-PLT-06: idioma de la interfaz del usuario ('en' o 'es').</summary>
    public string Idioma { get; private set; } = Idiomas.Ingles;
    public EstadoUsuario Estado { get; private set; }
    public int IntentosFallidos { get; private set; }
    public DateTimeOffset? BloqueadoHasta { get; private set; }
    public DateTimeOffset? UltimoAcceso { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }
    public DateTimeOffset? ActualizadoEn { get; private set; }

    public IReadOnlyCollection<UsuarioRol> Roles => _roles.AsReadOnly();

    private Usuario() { }

    public static Usuario CrearSuperAdmin(string nombre, string email, string passwordHash, DateTimeOffset ahora)
    {
        var usuario = Nuevo(null, nombre, email, Idiomas.Espanol, ahora);
        usuario.PasswordHash = Obligatorio(passwordHash);
        usuario.Estado = EstadoUsuario.Activo;
        usuario.EsSuperAdmin = true;
        return usuario;
    }

    /// <summary>Usuario activo con contraseña (el Dueño que crea la plataforma con la empresa).</summary>
    public static Usuario CrearDeEmpresa(
        Guid tenantId, string nombre, string email, string passwordHash, Guid rolId, string idioma, DateTimeOffset ahora)
    {
        var usuario = Nuevo(ValidarEmpresa(tenantId), nombre, email, idioma, ahora);
        usuario.PasswordHash = Obligatorio(passwordHash);
        usuario.Estado = EstadoUsuario.Activo;
        usuario.AsignarRol(rolId);
        return usuario;
    }

    /// <summary>RF-PLT-04: usuario invitado, sin contraseña hasta que acepte la invitación.</summary>
    public static Usuario Invitar(Guid tenantId, string nombre, string email, Guid rolId, string idioma, DateTimeOffset ahora)
    {
        var usuario = Nuevo(ValidarEmpresa(tenantId), nombre, email, idioma, ahora);
        usuario.Estado = EstadoUsuario.Invitado;
        usuario.AsignarRol(rolId);
        return usuario;
    }

    private static Usuario Nuevo(Guid? tenantId, string nombre, string email, string idioma, DateTimeOffset ahora) =>
        new()
        {
            TenantId = tenantId,
            Nombre = Texto.Obligatorio(nombre, 120, "El nombre del usuario"),
            Email = NormalizarEmail(email),
            Idioma = Idiomas.Validar(idioma),
            CreadoEn = ahora,
        };

    private static Guid ValidarEmpresa(Guid tenantId) =>
        tenantId == Guid.Empty ? throw new DomainException("El usuario debe pertenecer a una empresa.") : tenantId;

    private static string Obligatorio(string passwordHash) =>
        string.IsNullOrWhiteSpace(passwordHash) ? throw new DomainException("Falta la contraseña del usuario.") : passwordHash;

    public static string NormalizarEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@', StringComparison.Ordinal) || email.Trim().Length > 150)
            throw new DomainException("El correo no es válido.");
        return email.Trim().ToLowerInvariant();
    }

    public bool EstaBloqueadoTemporalmente(DateTimeOffset ahora) => BloqueadoHasta is { } hasta && hasta > ahora;

    public bool PuedeIniciarSesion(DateTimeOffset ahora) =>
        Estado == EstadoUsuario.Activo && PasswordHash is not null && !EstaBloqueadoTemporalmente(ahora);

    public void RegistrarAccesoFallido(DateTimeOffset ahora)
    {
        IntentosFallidos++;
        if (IntentosFallidos >= MaxIntentosFallidos)
        {
            BloqueadoHasta = ahora.Add(DuracionBloqueo);
            IntentosFallidos = 0;
        }
        ActualizadoEn = ahora;
    }

    public void RegistrarAccesoExitoso(DateTimeOffset ahora)
    {
        IntentosFallidos = 0;
        BloqueadoHasta = null;
        UltimoAcceso = ahora;
    }

    public void CambiarPasswordHash(string passwordHash, DateTimeOffset ahora)
    {
        PasswordHash = Obligatorio(passwordHash);
        ActualizadoEn = ahora;
    }

    /// <summary>El invitado define su contraseña y queda activo.</summary>
    public void AceptarInvitacion(string passwordHash, DateTimeOffset ahora)
    {
        if (Estado != EstadoUsuario.Invitado) throw new DomainException("La invitación ya fue usada.");
        PasswordHash = Obligatorio(passwordHash);
        Estado = EstadoUsuario.Activo;
        ActualizadoEn = ahora;
    }

    public void CambiarIdioma(string idioma, DateTimeOffset ahora)
    {
        Idioma = Idiomas.Validar(idioma);
        ActualizadoEn = ahora;
    }

    public void AsignarRol(Guid rolId)
    {
        if (rolId == Guid.Empty) throw new DomainException("El rol no es válido.");
        if (_roles.Exists(r => r.RolId == rolId)) return;
        _roles.Add(new UsuarioRol(rolId));
    }
}

/// <summary>Rol asignado a un usuario (tabla usuario_roles).</summary>
public sealed class UsuarioRol : IAuditable
{
    public Guid RolId { get; private set; }

    private UsuarioRol() { }

    public UsuarioRol(Guid rolId) => RolId = rolId;
}
