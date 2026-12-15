using Exteriores.SharedKernel.Domain;

namespace Exteriores.Plataforma.Domain.Seguridad;

/// <summary>
/// RF-PLT-04: enlace de un solo uso para que un usuario invitado cree su contraseña. Solo se
/// guarda el hash del token (como los tokens de renovación).
/// </summary>
public sealed class Invitacion : Entity, ITenantEntity
{
    public static readonly TimeSpan Vigencia = TimeSpan.FromDays(7);

    public Guid TenantId { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string TokenHash { get; private set; } = null!;
    public DateTimeOffset ExpiraEn { get; private set; }
    public DateTimeOffset? UsadaEn { get; private set; }
    public Guid? CreadaPor { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }

    private Invitacion() { }

    public static Invitacion Crear(Guid tenantId, Guid usuarioId, string tokenHash, Guid? creadaPor, DateTimeOffset ahora) =>
        new()
        {
            TenantId = tenantId,
            UsuarioId = usuarioId,
            TokenHash = tokenHash,
            ExpiraEn = ahora.Add(Vigencia),
            CreadaPor = creadaPor,
            CreadoEn = ahora,
        };

    public bool EstaVigente(DateTimeOffset ahora) => UsadaEn is null && ExpiraEn > ahora;

    public void MarcarUsada(DateTimeOffset ahora)
    {
        if (!EstaVigente(ahora)) throw new DomainException("La invitación venció o ya fue usada.");
        UsadaEn = ahora;
    }
}
