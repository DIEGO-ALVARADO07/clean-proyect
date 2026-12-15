using Exteriores.Plataforma.Application.Abstractions;
using Exteriores.Plataforma.Infrastructure.Persistence;
using Exteriores.Plataforma.Infrastructure.Seguridad;
using Exteriores.SharedKernel.Application;
using Exteriores.SharedKernel.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Exteriores.Plataforma.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registra la persistencia y los servicios técnicos del módulo Plataforma.</summary>
    public static IServiceCollection AddPlataformaInfrastructure(this IServiceCollection services)
    {
        services.AddModuloDbContext<PlataformaDbContext>(PlataformaDbContext.Modulo);
        services.AddScoped<IPlataformaDbContext>(sp => sp.GetRequiredService<PlataformaDbContext>());
        services.AddSingleton<IPasswordHasher, PasswordHasherService>();
        services.AddScoped<IConsecutivos, Consecutivos>();

        return services;
    }
}
