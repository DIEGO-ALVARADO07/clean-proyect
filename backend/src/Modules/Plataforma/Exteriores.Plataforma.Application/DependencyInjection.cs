using Exteriores.Plataforma.Application.Auditoria;
using Exteriores.Plataforma.Application.Auth;
using Exteriores.Plataforma.Application.Tenants;
using Exteriores.Plataforma.Application.Usuarios;
using Microsoft.Extensions.DependencyInjection;

namespace Exteriores.Plataforma.Application;

public static class DependencyInjection
{
    /// <summary>Registra los casos de uso del módulo Plataforma.</summary>
    public static IServiceCollection AddPlataformaApplication(this IServiceCollection services)
    {
        services.AddScoped<SesionService>();
        services.AddScoped<LoginHandler>();
        services.AddScoped<RefreshHandler>();
        services.AddScoped<LogoutHandler>();
        services.AddScoped<CrearSuperAdminInicialHandler>();
        services.AddScoped<CrearEmpresaHandler>();
        services.AddScoped<CambiarEstadoEmpresaHandler>();
        services.AddScoped<ListarEmpresasHandler>();
        services.AddScoped<ListarUsuariosHandler>();
        services.AddScoped<InvitarUsuarioHandler>();
        services.AddScoped<AceptarInvitacionHandler>();
        services.AddScoped<CambiarIdiomaHandler>();
        services.AddScoped<ConsultarAuditoriaHandler>();
        return services;
    }
}
