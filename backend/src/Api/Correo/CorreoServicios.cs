using System.ComponentModel.DataAnnotations;
using Exteriores.Plataforma.Application.Abstractions;
using Microsoft.Extensions.Options;

namespace Exteriores.Api.Correo;

/// <summary>Dirección pública de la aplicación web (App:UrlBase), para los enlaces de los correos.</summary>
public sealed class AppOptions
{
    public const string SectionName = "App";

    [Required, Url] public string UrlBase { get; init; } = "http://localhost:4200";
}

internal sealed class EnlacesApp(IOptions<AppOptions> options) : IEnlacesApp
{
    private readonly Uri _base = new(options.Value.UrlBase.TrimEnd('/') + "/");

    public Uri AceptarInvitacion(string token) => new(_base, $"aceptar-invitacion?token={Uri.EscapeDataString(token)}");
}

/// <summary>
/// Envío de correo de desarrollo: no envía nada, solo deja el correo en el log (con el enlace) para
/// poder probar el flujo. En producción se reemplaza por el proveedor transaccional.
/// </summary>
internal sealed partial class CorreoEnLog(ILogger<CorreoEnLog> logger) : IEmailSender
{
    public Task EnviarAsync(CorreoSaliente correo, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(correo);
        LogCorreo(logger, correo.Para, correo.Asunto, correo.Texto);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Correo (no enviado, modo log) para {Para}: {Asunto}\n{Texto}")]
    private static partial void LogCorreo(ILogger logger, string para, string asunto, string texto);
}
