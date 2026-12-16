using Exteriores.Clientes.Infrastructure.Persistence;
using Exteriores.Plataforma.Infrastructure.Persistence;
using Exteriores.SharedKernel.Application;
using Exteriores.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Exteriores.Api.Persistencia;

/// <summary>
/// Lo usa SOLO "dotnet ef" (migraciones). Se conecta con el usuario administrador
/// (ConnectionStrings:ExterioresMigraciones), dueño de las tablas; la API en ejecución usa
/// el usuario sin privilegios (ConnectionStrings:Exteriores).
/// </summary>
public abstract class ModuloDesignTimeFactory<TContext>(string modulo) : IDesignTimeDbContextFactory<TContext>
    where TContext : DbContext
{
    public TContext CreateDbContext(string[] args)
    {
        var config = new ConfigurationBuilder()
            .AddUserSecrets<PlataformaDesignTimeFactory>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = config.GetConnectionString(NpgsqlModuleOptions.MigrationsConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Falta la cadena de conexión '{NpgsqlModuleOptions.MigrationsConnectionStringName}' (usuario administrador).");

        var options = new DbContextOptionsBuilder<TContext>();
        options.UseExterioresNpgsql(connectionString, modulo);
        return Crear(options.Options, new TenantContextSistema());
    }

    protected abstract TContext Crear(DbContextOptions<TContext> options, ITenantContext tenantContext);
}

public sealed class PlataformaDesignTimeFactory() : ModuloDesignTimeFactory<PlataformaDbContext>(PlataformaDbContext.Modulo)
{
    protected override PlataformaDbContext Crear(DbContextOptions<PlataformaDbContext> options, ITenantContext tenantContext) =>
        new(options, tenantContext);
}

public sealed class ClientesDesignTimeFactory() : ModuloDesignTimeFactory<ClientesDbContext>(ClientesDbContext.Modulo)
{
    protected override ClientesDbContext Crear(DbContextOptions<ClientesDbContext> options, ITenantContext tenantContext) =>
        new(options, tenantContext);
}
