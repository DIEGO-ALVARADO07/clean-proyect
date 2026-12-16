using Exteriores.Clientes.Application;
using Exteriores.Clientes.Infrastructure.Persistence;
using Exteriores.SharedKernel.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Exteriores.Clientes.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registra la persistencia del módulo Clientes y propiedades.</summary>
    public static IServiceCollection AddClientesInfrastructure(this IServiceCollection services)
    {
        services.AddModuloDbContext<ClientesDbContext>(ClientesDbContext.Modulo);
        services.AddScoped<IClientesDbContext>(sp => sp.GetRequiredService<ClientesDbContext>());
        return services;
    }
}
