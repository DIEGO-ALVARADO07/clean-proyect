namespace Exteriores.Plataforma.Application.Abstractions;

/// <summary>Correo transaccional listo para enviar (RF-COM-01).</summary>
public sealed record CorreoSaliente(string Para, string Asunto, string Html, string Texto);

/// <summary>
/// Envío de correo. En desarrollo y pruebas lo implementa un registro en el log; en producción,
/// el proveedor transaccional (Resend o Amazon SES) sin cambiar los casos de uso.
/// </summary>
public interface IEmailSender
{
    Task EnviarAsync(CorreoSaliente correo, CancellationToken ct);
}

/// <summary>Dirección pública de la aplicación web, para armar los enlaces de los correos.</summary>
public interface IEnlacesApp
{
    Uri AceptarInvitacion(string token);
}
