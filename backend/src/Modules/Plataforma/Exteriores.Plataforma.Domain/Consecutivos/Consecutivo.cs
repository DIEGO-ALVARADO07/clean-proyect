using Exteriores.SharedKernel.Domain;

namespace Exteriores.Plataforma.Domain.Consecutivos;

/// <summary>
/// Siguiente número de un tipo de documento por empresa. Solo lo cambia <c>IConsecutivos</c> con
/// una instrucción atómica; esta clase existe para crear la tabla.
/// </summary>
public sealed class Consecutivo : ITenantEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string TipoDocumento { get; private set; } = null!;
    public string Prefijo { get; private set; } = "";
    public long SiguienteNumero { get; private set; }

    private Consecutivo() { }
}
