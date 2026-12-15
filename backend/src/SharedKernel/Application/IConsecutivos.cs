namespace Exteriores.SharedKernel.Application;

/// <summary>Documentos que llevan número legible y consecutivo por empresa.</summary>
public static class TiposConsecutivo
{
    public const string Cotizacion = "cotizacion";
    public const string Trabajo = "trabajo";
    public const string Factura = "factura";

    public const string Check = "('cotizacion','trabajo','factura')";
}

/// <summary>
/// Entrega el siguiente número de un documento de la empresa (EST-000001, JOB-000001...). Debe
/// llamarse dentro de una transacción (<see cref="IUnidadDeTrabajo"/>): la fila del consecutivo
/// queda bloqueada hasta confirmar, y si la transacción se deshace el número no se pierde.
/// </summary>
public interface IConsecutivos
{
    Task<string> SiguienteAsync(string tipoDocumento, string prefijo, CancellationToken ct);
}
