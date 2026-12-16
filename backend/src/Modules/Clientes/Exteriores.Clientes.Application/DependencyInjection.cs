using Microsoft.Extensions.DependencyInjection;

namespace Exteriores.Clientes.Application;

public static class DependencyInjection
{
    /// <summary>Registra los casos de uso del módulo Clientes y propiedades.</summary>
    public static IServiceCollection AddClientesApplication(this IServiceCollection services)
    {
        services.AddScoped<CrearClienteHandler>();
        services.AddScoped<ActualizarClienteHandler>();
        services.AddScoped<CambiarEstadoClienteHandler>();
        services.AddScoped<ObtenerClienteHandler>();
        services.AddScoped<ListarClientesHandler>();
        services.AddScoped<ListarEtiquetasHandler>();
        services.AddScoped<CrearPropiedadHandler>();
        services.AddScoped<ActualizarPropiedadHandler>();
        services.AddScoped<CambiarEstadoPropiedadHandler>();
        services.AddScoped<VincularClienteHandler>();
        services.AddScoped<DesvincularClienteHandler>();
        services.AddScoped<ObtenerPropiedadHandler>();
        services.AddScoped<ListarPropiedadesHandler>();
        return services;
    }
}
