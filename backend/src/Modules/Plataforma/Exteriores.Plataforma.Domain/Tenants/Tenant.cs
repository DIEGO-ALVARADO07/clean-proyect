using System.Text.RegularExpressions;
using Exteriores.SharedKernel.Domain;

namespace Exteriores.Plataforma.Domain.Tenants;

/// <summary>Empresa cliente del SaaS (una empresa de limpieza de exteriores en EE. UU.). Sus datos quedan aislados.</summary>
public sealed partial class Tenant : AggregateRoot, IAuditable
{
    public const string ZonaHorariaPorDefecto = "America/New_York";
    public const string MonedaPorDefecto = "USD";
    public const string IdiomaPorDefecto = Idiomas.Ingles;

    public string NombreComercial { get; private set; } = null!;
    public string? RazonSocial { get; private set; }

    /// <summary>Employer Identification Number (se necesitará para el registro 10DLC). Opcional.</summary>
    public string? Ein { get; private set; }

    /// <summary>Estado de EE. UU. donde opera (código de 2 letras, ej. FL).</summary>
    public string? EstadoEeuu { get; private set; }
    public Guid PlanId { get; private set; }
    public EstadoTenant Estado { get; private set; }
    public string? EmailContacto { get; private set; }
    public string? TelefonoContacto { get; private set; }
    public string ZonaHoraria { get; private set; } = ZonaHorariaPorDefecto;
    public string Moneda { get; private set; } = MonedaPorDefecto;
    public string IdiomaDefecto { get; private set; } = IdiomaPorDefecto;
    public DateOnly? FechaVencimientoPlan { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }
    public DateTimeOffset? ActualizadoEn { get; private set; }

    private Tenant() { }

    public static Tenant Crear(
        string nombreComercial, Guid planId, DateTimeOffset ahora,
        string? razonSocial = null, string? ein = null, string? estadoEeuu = null, string? emailContacto = null,
        string? telefonoContacto = null, string? zonaHoraria = null, string? idiomaDefecto = null)
    {
        if (planId == Guid.Empty) throw new DomainException("La empresa debe tener un plan.");

        var zona = Texto.Opcional(zonaHoraria, 50, "La zona horaria") ?? ZonaHorariaPorDefecto;
        if (!FechaEmpresa.ZonaValida(zona)) throw new DomainException($"La zona horaria '{zona}' no existe.");

        var estado = Texto.Codigo(estadoEeuu, 2, "El estado");
        if (estado is not null && !FormatoEstado().IsMatch(estado))
            throw new DomainException("El estado debe ser el código de 2 letras (ej. FL, TX).");

        var tenant = new Tenant
        {
            NombreComercial = Texto.Obligatorio(nombreComercial, 150, "El nombre comercial"),
            RazonSocial = Texto.Opcional(razonSocial, 200, "La razón social"),
            Ein = Texto.Opcional(ein, 20, "El EIN"),
            EstadoEeuu = estado,
            PlanId = planId,
            Estado = EstadoTenant.Activo,
            EmailContacto = Texto.Opcional(emailContacto, 150, "El correo de contacto")?.ToLowerInvariant(),
            TelefonoContacto = Texto.Opcional(telefonoContacto, 20, "El teléfono de contacto"),
            ZonaHoraria = zona,
            IdiomaDefecto = Idiomas.Validar(idiomaDefecto ?? IdiomaPorDefecto),
            CreadoEn = ahora,
        };
        tenant.Raise(new TenantCreado(tenant.Id, tenant.NombreComercial, ahora));
        return tenant;
    }

    /// <summary>Bloquea el acceso de la empresa conservando sus datos (RF-PLT-02).</summary>
    public void Suspender(DateTimeOffset ahora)
    {
        if (Estado == EstadoTenant.Cancelado) throw new DomainException("No se puede suspender una empresa cancelada.");
        if (Estado == EstadoTenant.Suspendido) return;

        Estado = EstadoTenant.Suspendido;
        ActualizadoEn = ahora;
        Raise(new TenantSuspendido(Id, ahora));
    }

    public void Reactivar(DateTimeOffset ahora)
    {
        if (Estado == EstadoTenant.Cancelado) throw new DomainException("No se puede reactivar una empresa cancelada.");
        if (Estado == EstadoTenant.Activo) return;

        Estado = EstadoTenant.Activo;
        ActualizadoEn = ahora;
        Raise(new TenantReactivado(Id, ahora));
    }

    [GeneratedRegex("^[A-Z]{2}$")]
    private static partial Regex FormatoEstado();
}
